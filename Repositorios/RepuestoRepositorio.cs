using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;

namespace TallerBecerraAguilera.Repositorios
{
    public class RepuestoRepositorio : IRepuestoRepositorio
    {
        public IQueryable<Repuesto> Query()
        {
            return _context.Repuesto
                .AsNoTracking()
                .Include(r => r.Proveedor);
        }

        private readonly ApplicationDbContext _context;

        public RepuestoRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Repuesto>> GetAllAsync()
        {
            return await _context.Repuesto
                .Include(r => r.Proveedor)
                .ToListAsync();
        }

        public async Task<Repuesto?> GetByIdAsync(int id)
        {
            return await _context.Repuesto
                .Include(r => r.Proveedor)
                .FirstOrDefaultAsync(r => r.id == id);
        }

        public async Task AddAsync(Repuesto repuesto)
        {
            _context.Repuesto.Add(repuesto);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Repuesto repuesto)
        {
            _context.Repuesto.Update(repuesto);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var repuesto = await _context.Repuesto.FindAsync(id);
            if (repuesto != null)
            {
                try
                {
                    _context.Repuesto.Remove(repuesto);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    throw new InvalidOperationException("No se pudo eliminar el repuesto porque está asociado a otras entidades.");
                }
            }
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Repuesto.AnyAsync(r => r.id == id);
        }
    }
}

