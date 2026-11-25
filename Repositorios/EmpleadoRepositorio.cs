using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios
{
    public class EmpleadoRepositorio : IEmpleadoRepositorio
    {
        private readonly ApplicationDbContext _context;

        public EmpleadoRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public IQueryable<Empleado> Query()
        {
            return _context.Empleado.AsNoTracking().AsQueryable();
        }

        public async Task<IEnumerable<Empleado>> GetAllAsync()
        {
            return await _context.Empleado
                                 .OrderBy(e => e.Nombre)
                                 .ThenBy(e => e.Apellido)
                                 .ToListAsync();
        }

        public async Task<Empleado?> GetByIdAsync(int id)
        {
            return await _context.Empleado.FindAsync(id);
        }

        public async Task<Empleado?> GetByUsuarioIdAsync(int usuarioId)
        {
            return await _context.Empleado.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);
        }

        public async Task AddAsync(Empleado empleado)
        {
            _context.Empleado.Add(empleado);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Empleado empleado)
        {
            _context.Empleado.Update(empleado);
            await _context.SaveChangesAsync();
        }

        // Delete con manejo de FK
        public async Task<(bool ok, string mensaje)> DeleteAsync(int id)
        {
            var empleado = await _context.Empleado.FindAsync(id);
            if (empleado == null)
                return (false, "El empleado no existe.");

            try
            {
                _context.Empleado.Remove(empleado);
                await _context.SaveChangesAsync();
                return (true, "Empleado eliminado exitosamente.");
            }
            catch (DbUpdateException)
            {
                return (false, "No se pudo eliminar el empleado porque está asociado a otras entidades.");
            }
            catch (Exception)
            {
                return (false, "Ocurrió un error inesperado al eliminar el empleado.");
            }
        }

        public async Task<PaginatedList<Empleado>> GetAllPaginatedAsync(int pageIndex, int pageSize)
        {
            var query = _context.Empleado
                .OrderBy(e => e.Nombre)
                .ThenBy(e => e.Apellido)
                .AsQueryable();

            return await PaginatedList<Empleado>.CreateAsync(query, pageIndex, pageSize);
        }
    }
}

