using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace TallerBecerraAguilera.Repositorios
{
    public class OtRepuestoRepositorio : IOtRepuestoRepositorio
    {
        private readonly ApplicationDbContext _context;

        public OtRepuestoRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public IQueryable<OtRepuesto> Query()
        {
            return _context.OtRepuesto
                .Include(x => x.Repuesto)
                .Include(x => x.OrdenTrabajo)
                .Include(x => x.Empleado);
        }

        public async Task<List<OtRepuesto>> ObtenerPorOTAsync(int otId)
        {
            return await Query()
                .Where(x => x.ot_id == otId)
                .OrderByDescending(x => x.id)
                .ToListAsync();
        }

        public async Task<(bool ok, string mensaje)> UsarRepuestoAsync(
            int otId,
            int repuestoId,
            int empleadoId,
            int cantidad)
        {
            if (cantidad <= 0)
                return (false, "La cantidad debe ser mayor a cero.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var ahora = DateTime.Now;
                int filasAfectadas = await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE repuesto SET cantidad_stock = cantidad_stock - {cantidad}, updated_at = {ahora} WHERE id = {repuestoId} AND cantidad_stock >= {cantidad}");

                if (filasAfectadas == 0)
                {
                    await transaction.RollbackAsync();
                    var existe = await _context.Repuesto.AsNoTracking().AnyAsync(r => r.id == repuestoId);
                    return (false, existe ? "No hay stock suficiente para este repuesto." : "Repuesto no encontrado.");
                }

                var existente = await _context.OtRepuesto
                    .FirstOrDefaultAsync(x => x.ot_id == otId && x.repuesto_id == repuestoId);

                if (existente != null)
                {
                    existente.cantidad_usada += cantidad;
                }
                else
                {
                    var registro = new OtRepuesto
                    {
                        ot_id = otId,
                        repuesto_id = repuestoId,
                        empleado_id = empleadoId,
                        cantidad_usada = cantidad
                    };
                    _context.OtRepuesto.Add(registro);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Sincroniza entidad ya trackeada en el mismo DbContext tras el UPDATE directo
                var tracked = _context.ChangeTracker.Entries<Repuesto>()
                    .FirstOrDefault(e => e.Entity.id == repuestoId);
                if (tracked != null)
                    await tracked.ReloadAsync();

                return (true, "Repuesto usado correctamente.");
            }
            catch
            {
                await transaction.RollbackAsync();
                return (false, "Ocurrió un error al usar el repuesto.");
            }
        }

        public async Task EliminarAsync(int id)
        {
            var entidad = await _context.OtRepuesto.FindAsync(id);
            if (entidad != null)
            {
                _context.OtRepuesto.Remove(entidad);
                await _context.SaveChangesAsync();
            }
        }
    }
}

