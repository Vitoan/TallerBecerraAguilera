using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace TallerBecerraAguilera.Repositorios
{
    public class ProveedorRepositorio : IProveedorRepositorio
    {
        public IQueryable<Proveedor> Query()
        {
            return _context.Proveedor.AsQueryable();
        }   

        private readonly ApplicationDbContext _context;

        public ProveedorRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Proveedor>> GetAllAsync()
        {
            return await _context.Proveedor.ToListAsync();
        }

        public async Task<Proveedor?> GetByIdAsync(int id)
        {
            // Podríamos incluir Repuesto si fuera necesario, pero por ahora solo el proveedor
            return await _context.Proveedor.FindAsync(id); 
        }

        // **NUEVO:** Obtener por Nombre (para validación de unicidad)
        public async Task<Proveedor?> GetByNameAsync(string nombre)
        {
            return await _context.Proveedor.FirstOrDefaultAsync(p => p.Nombre == nombre);
        }

        public async Task AddAsync(Proveedor proveedor)
        {
            // Manejo de fechas de auditoría
            proveedor.Created_at = DateTime.Now;
            proveedor.Updated_at = DateTime.Now;
            
            _context.Proveedor.Add(proveedor);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Proveedor proveedor)
        {
            var existente = await _context.Proveedor.FindAsync(proveedor.Id);
            if (existente == null) throw new Exception("Proveedor no encontrado");

            existente.Nombre = proveedor.Nombre;
            existente.Contacto = proveedor.Contacto;
            existente.Telefono = proveedor.Telefono;
            existente.CondicionesCompra = proveedor.CondicionesCompra;
            existente.Updated_at = DateTime.Now;

            await _context.SaveChangesAsync();
        }


        public async Task DeleteAsync(int id)
{
    var proveedor = await GetByIdAsync(id);
    if (proveedor != null)
    {
        try
        {
            _context.Proveedor.Remove(proveedor);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("No se pudo eliminar el proveedor porque está asociado a otras entidades.");
        }
    }
}

    }
}
