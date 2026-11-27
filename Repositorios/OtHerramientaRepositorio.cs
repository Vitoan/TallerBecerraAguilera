using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace TallerBecerraAguilera.Repositorios
{
    public class OtHerramientaRepositorio : IOtHerramientaRepositorio
    {
        private readonly ApplicationDbContext _context;

        public OtHerramientaRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public IQueryable<OtHerramienta> Query()
        {
            return _context.OtHerramienta
                .Include(o => o.Herramienta)
                .Include(o => o.Empleado)
                .Include(o => o.OrdenTrabajo);
        }

        public async Task<List<OtHerramienta>> ObtenerPorOTAsync(int otId)
        {
            return await _context.OtHerramienta
                .Include(o => o.Herramienta)
                .Include(o => o.Empleado)
                .Where(o => o.ot_id == otId)
                .OrderByDescending(o => o.fecha_prestamo)
                .ToListAsync();
        }

        public async Task<OtHerramienta?> ObtenerPorIdAsync(int id)
        {
            return await _context.OtHerramienta
                .Include(o => o.Herramienta)
                .Include(o => o.OrdenTrabajo)
                .Include(o => o.Empleado)
                .FirstOrDefaultAsync(o => o.id == id);
        }

        public async Task CrearAsync(OtHerramienta entidad)
        {
            _context.OtHerramienta.Add(entidad);
            await _context.SaveChangesAsync();
        }

        public async Task<(bool ok, string mensaje)> PrestarHerramientaAsync(OtHerramienta entidad)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var herramienta = await _context.Herramienta
                    .FirstOrDefaultAsync(h => h.Id == entidad.herramienta_id);

                if (herramienta == null || herramienta.Estado != EstadoHerramienta.Disponible)
                    return (false, "La herramienta ya no está disponible para préstamo.");

                entidad.fecha_prestamo = DateTime.Now;
                _context.OtHerramienta.Add(entidad);

                herramienta.Estado = EstadoHerramienta.EnUso;
                herramienta.Updated_at = DateTime.Now;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return (true, "Préstamo registrado correctamente.");
            }
            catch
            {
                await transaction.RollbackAsync();
                return (false, "Ocurrió un error al registrar el préstamo.");
            }
        }

        public async Task EliminarAsync(int id)
        {
            var entidad = await ObtenerPorIdAsync(id);
            if (entidad != null)
            {
                _context.OtHerramienta.Remove(entidad);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<OtHerramienta>> ObtenerPorEmpleado(int empleadoId)
        {
            return await _context.OtHerramienta
                .Include(x => x.Herramienta)
                .Include(x => x.OrdenTrabajo)
                .Where(x => x.empleado_id == empleadoId)
                .OrderByDescending(x => x.fecha_prestamo)
                .ToListAsync();
        }

        public async Task<List<OtHerramienta>> ObtenerPendientesPorEmpleado(int empleadoId)
        {
            return await _context.OtHerramienta
                .Include(x => x.Herramienta)
                .Include(x => x.OrdenTrabajo)
                .Where(x =>
                    x.empleado_id == empleadoId &&
                    x.fecha_devolucion == null)
                .OrderByDescending(x => x.fecha_prestamo)
                .ToListAsync();
        }

        public async Task<bool> DevolverHerramienta(int id, int empleadoId)
        {
            var registro = await ObtenerPorIdAsync(id);

            if (registro == null)
                return false;

            if (registro.empleado_id != empleadoId)
                return false;

            if (registro.fecha_devolucion != null)
                return false;

            registro.fecha_devolucion = DateTime.Now;

            var herramienta = await _context.Herramienta
                .FirstOrDefaultAsync(x => x.Id == registro.herramienta_id);

            if (herramienta == null)
                return false;

            herramienta.Estado = EstadoHerramienta.Disponible;

            await _context.SaveChangesAsync();
            return true;
        }
    }
}

