using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Repositorios
{
    public class HerramientaRepositorio : IHerramientaRepositorio
    {
        private readonly ApplicationDbContext _context;

        public HerramientaRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Herramienta>> GetAllAsync()
        {
            return await _context.Herramienta.ToListAsync();
        }

        public async Task<Herramienta?> GetByIdAsync(int id)
        {
            return await _context.Herramienta.FindAsync(id);
        }

        public async Task AddAsync(Herramienta herramienta)
        {
            _context.Add(herramienta);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Herramienta herramienta)
        {
            _context.Update(herramienta);
            await _context.SaveChangesAsync();
        }

        // Delete con manejo de FK
        public async Task<(bool ok, string mensaje)> DeleteAsync(int id)
        {
            var herramienta = await _context.Herramienta.FindAsync(id);
            if (herramienta == null)
                return (false, "La herramienta no existe.");

            try
            {
                _context.Herramienta.Remove(herramienta);
                await _context.SaveChangesAsync();
                return (true, "Herramienta eliminada correctamente.");
            }
            catch (DbUpdateException)
            {
                return (false, "No se pudo eliminar la herramienta porque está asociada a otras entidades.");
            }
            catch (Exception)
            {
                return (false, "Ocurrió un error inesperado al eliminar la herramienta.");
            }
        }

        public IQueryable<Herramienta> Query()
        {
            return _context.Herramienta.AsNoTracking();
        }
    }
}

