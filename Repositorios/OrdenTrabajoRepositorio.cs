using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Data;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios
{
    public class OrdenTrabajoRepositorio : IOrdenTrabajoRepositorio
    {
        
        public IQueryable<OrdenTrabajo> Query()
        {
            return _context.OrdenTrabajo
                .Include(o => o.Vehiculo)
                    .ThenInclude(v => v!.Cliente)
                .Include(o => o.Empleado)
                .AsQueryable();
        }

        public async Task<Empleado?> GetEmpleadoByUserIdAsync(int usuarioId)
        {
            return await _context.Empleado
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);
        }

        public async Task<PaginatedList<OrdenTrabajo>> GetAllPaginatedAsync(int pageIndex, int pageSize)
        {
            // Preparamos la consulta pero NO la ejecutamos todavía (no usamos ToListAsync aquí)
            var query = _context.OrdenTrabajo
                .Include(o => o.Vehiculo).ThenInclude(v => v!.Cliente)
                .Include(o => o.Empleado)
                .OrderByDescending(o => o.FechaIngreso) // Ordenamos por fecha (las más nuevas primero)
                .AsQueryable();

            // El helper se encarga de ejecutar el SQL con LIMIT y OFFSET
            return await PaginatedList<OrdenTrabajo>.CreateAsync(query, pageIndex, pageSize);
        }
        private readonly ApplicationDbContext _context;

        public OrdenTrabajoRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<OrdenTrabajo>> GetAllAsync()
        {
            return await _context.OrdenTrabajo
                .Include(o => o.Vehiculo)
                    .ThenInclude(v => v!.Cliente)
                .Include(o => o.Empleado)
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync();
        }

        public async Task<OrdenTrabajo?> GetByIdAsync(int id)
        {
            return await _context.OrdenTrabajo
                .Include(o => o.Vehiculo)
                    .ThenInclude(v => v!.Cliente)
                .Include(o => o.Empleado)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task AddAsync(OrdenTrabajo ot)
        {
            ot.Created_at = DateTime.Now;
            ot.Updated_at = DateTime.Now;
            if (ot.FechaIngreso == default)
                ot.FechaIngreso = DateTime.Now;

            _context.OrdenTrabajo.Add(ot);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(OrdenTrabajo ot)
        {
            ot.Updated_at = DateTime.Now;
            _context.OrdenTrabajo.Update(ot);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            // Primero borrar los OtHerramienta relacionados
            var herramienta = await _context.OtHerramienta
                .Where(h => h.ot_id == id)
                .ToListAsync();
            if (herramienta.Any())
                _context.OtHerramienta.RemoveRange(herramienta);

            // Después borrar los OtRepuesto relacionados
            var repuesto = await _context.OtRepuesto
                .Where(r => r.ot_id == id)
                .ToListAsync();
            if (repuesto.Any())
                _context.OtRepuesto.RemoveRange(repuesto);

            // Por último, borrar la Orden de Trabajo
            var ot = await _context.OrdenTrabajo.FindAsync(id);
            if (ot != null)
                _context.OrdenTrabajo.Remove(ot);

            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.OrdenTrabajo.AnyAsync(o => o.Id == id);
        }

        public async Task<IEnumerable<Vehiculo>> GetAllVehiculosAsync()
        {
            return await _context.Vehiculo.Include(v => v.Cliente).ToListAsync();
        }

        public async Task<IEnumerable<Empleado>> GetAllEmpleadosAsync()
        {
            return await _context.Empleado.ToListAsync();
        }

        public async Task<List<Vehiculo>> BuscarVehiculosAsync(string? term)
        {
            var query = _context.Vehiculo.AsNoTracking().Include(v => v.Cliente).AsQueryable();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var t = term.Trim().ToLower();
                query = query.Where(v =>
                    v.patente.ToLower().Contains(t) ||
                    (v.Cliente != null && (v.Cliente.Nombre.ToLower().Contains(t) || v.Cliente.Apellido.ToLower().Contains(t))));
            }

            return await query.OrderBy(v => v.patente).Take(20).ToListAsync();
        }

        public async Task<List<Empleado>> BuscarEmpleadosAsync(string? term)
        {
            var query = _context.Empleado.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var t = term.Trim().ToLower();
                query = query.Where(e =>
                    e.Nombre.ToLower().Contains(t) ||
                    e.Apellido.ToLower().Contains(t));
            }

            return await query.OrderBy(e => e.Apellido).ThenBy(e => e.Nombre).Take(20).ToListAsync();
        }

        public async Task<int> GetCountByEstadoAsync(EstadoOrden estado)
        {
            return await _context.OrdenTrabajo.CountAsync(o => o.Estado == estado);
        }

        public async Task<int> GetStockCriticoCountAsync()
        {
            return await _context.Repuesto
                .CountAsync(r => r.cantidadStock <= r.stockMinimo && r.stockMinimo > 0);
        }

        public async Task<int> GetCountByEmpleadoAndEstadoAsync(int empleadoId, EstadoOrden estado)
        {
            return await _context.OrdenTrabajo
                .CountAsync(o => o.EmpleadoId == empleadoId && o.Estado == estado);
        }

        public async Task<List<OrdenTrabajo>> GetByEmpleadoAsync(int empleadoId)
        {
            return await _context.OrdenTrabajo
                .Where(o => o.EmpleadoId == empleadoId)
                .Include(o => o.Vehiculo)
                    .ThenInclude(v => v!.Cliente)
                .Include(o => o.Empleado)
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync();
        }

        public async Task<PaginatedList<OrdenTrabajo>> GetByEmpleadoPaginatedAsync(int empleadoId, int pageIndex, int pageSize)
        {
            var query = _context.OrdenTrabajo
                .Where(o => o.EmpleadoId == empleadoId)
                .Include(o => o.Vehiculo)
                    .ThenInclude(v => v!.Cliente)
                .Include(o => o.Empleado)
                .OrderByDescending(o => o.FechaIngreso)
                .AsQueryable();

            return await PaginatedList<OrdenTrabajo>.CreateAsync(query, pageIndex, pageSize);
        }

        public async Task<List<OrdenTrabajo>> ObtenerPorEmpleadoYEstadoAsync(int empleadoId, EstadoOrden estado)
    {
            return await _context.OrdenTrabajo
                .Where(o => o.EmpleadoId == empleadoId && o.Estado == estado)
                .OrderBy(o => o.Id)
                .ToListAsync();
        }
    }
}

