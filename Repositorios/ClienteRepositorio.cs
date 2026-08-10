using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace TallerBecerraAguilera.Repositorios
{
    public class ClienteRepositorio : IClienteRepositorio
    {
        public IQueryable<Cliente> Query()
        {
            return _context.Cliente.AsQueryable();
        }

        public async Task<List<Cliente>> BuscarPorTerminoAsync(string term)
        {
            if (string.IsNullOrEmpty(term)) 
                return new List<Cliente>();

            return await _context.Cliente
                .Where(c => c.Nombre.Contains(term) || 
                            c.Apellido.Contains(term) || 
                            c.Dni.Contains(term))
                .OrderBy(c => c.Apellido)
                .Take(10) // Limitamos a 10 para no saturar la red
                .ToListAsync();
        }
        private readonly ApplicationDbContext _context;

        public ClienteRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        // Obtener todos los cliente (LISTAR)
        public async Task<List<Cliente>> GetAllAsync()
        {
            return await _context.Cliente.ToListAsync();
        }

        // Obtener un cliente por ID (INCLUYE VEHÍCULOS para la vista Details)
        public async Task<Cliente?> GetByIdAsync(int id)
        {
            return await _context.Cliente
                .Include(c => c.Vehiculo) // Carga los vehículos asociados
                .FirstOrDefaultAsync(c => c.Id == id);
        }
        
        // Obtener por DNI (para validación de unicidad)
        public async Task<Cliente?> GetByDniAsync(string dni)
        {
            return await _context.Cliente.FirstOrDefaultAsync(c => c.Dni == dni);
        }

        // Comprobar existencia (para manejo de concurrencia en Edit)
        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Cliente.AnyAsync(c => c.Id == id);
        }

        // Agregar un nuevo cliente (CREAR)
        public async Task AddAsync(Cliente cliente)
        {
            cliente.Created_at = DateTime.Now;
            cliente.Updated_at = DateTime.Now;
            _context.Cliente.Add(cliente);
            await _context.SaveChangesAsync();
        }

        // Actualizar un cliente existente (ACTUALIZAR)
        public async Task UpdateAsync(Cliente cliente)
        {
            cliente.Updated_at = DateTime.Now;
            _context.Cliente.Update(cliente);
            await _context.SaveChangesAsync();
        }

        // Eliminar un cliente por ID (ELIMINAR)
        // Eliminar un cliente por ID (ELIMINAR) con manejo de FK
        public async Task<(bool ok, string mensaje)> DeleteAsync(int id)
        {
            try
            {
                var cliente = await GetByIdAsync(id);
                if (cliente == null)
                    return (false, "Cliente no encontrado.");

                _context.Cliente.Remove(cliente);
                await _context.SaveChangesAsync();
                return (true, "Cliente eliminado correctamente.");
            }
            catch (DbUpdateException)
            {
                // Esto captura los errores de clave foránea
                return (false, "No se pudo eliminar el cliente porque tiene registros asociados (vehículos, órdenes, etc.).");
            }
            catch (Exception ex)
            {
                // Captura cualquier otro error
                return (false, $"Ocurrió un error al eliminar el cliente: {ex.Message}");
            }
        }   
    }
}
