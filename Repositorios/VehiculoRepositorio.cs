using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;

// ¡Notar que no implementa ninguna interfaz!
namespace TallerBecerraAguilera.Repositorios
{
    public class VehiculoRepositorio : IVehiculoRepositorio 
    {
        public IQueryable<Vehiculo> Query()
        {
            return _context.Vehiculo
                .Include(v => v.Cliente)
                .AsQueryable(); 
        }

        private readonly ApplicationDbContext _context;

        public VehiculoRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        // Obtener todos los vehículos con el cliente asociado
        public async Task<IEnumerable<Vehiculo>> GetAllAsync()
        {
            return await _context.Vehiculo
                .Include(v => v.Cliente)
                .ToListAsync();
        }

        // Obtener un vehículo por ID
        public async Task<Vehiculo?> GetByIdAsync(int id)
        {
            return await _context.Vehiculo
                .Include(v => v.Cliente)
                .FirstOrDefaultAsync(v => v.id == id);
        }

        // Obtener un vehículo por patente (útil para validaciones)
        public async Task<Vehiculo?> GetByPatenteAsync(string patente)
        {
            return await _context.Vehiculo
                .FirstOrDefaultAsync(v => v.patente == patente);
        }

        // Agregar un nuevo vehículo
        public async Task AddAsync(Vehiculo vehiculo)
        {
            _context.Add(vehiculo);
            await _context.SaveChangesAsync();
        }

        // Actualizar un vehículo
        public async Task UpdateAsync(Vehiculo vehiculo)
        {
            var existingVehiculo = await _context.Vehiculo.FindAsync(vehiculo.id);
            if (existingVehiculo == null)
                throw new Exception("Vehículo no encontrado.");

            existingVehiculo.patente = vehiculo.patente;
            existingVehiculo.marca = vehiculo.marca;
            existingVehiculo.modelo = vehiculo.modelo;
            existingVehiculo.anio = vehiculo.anio;
            existingVehiculo.tipo = vehiculo.tipo;
            existingVehiculo.clienteId = vehiculo.clienteId;
            existingVehiculo.observaciones = vehiculo.observaciones;

            await _context.SaveChangesAsync();
        }


        // Eliminar un vehículo
        public async Task DeleteAsync(int id)
        {
            var vehiculo = await _context.Vehiculo.FindAsync(id);
            if (vehiculo != null)
            {
                try
                {
                    _context.Vehiculo.Remove(vehiculo);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    throw new InvalidOperationException("No se pudo eliminar el vehículo porque está asociado a otras entidades.");
                }
            }
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Vehiculo.AnyAsync(v => v.id == id);
        }

        // Obtener todos los cliente (necesario para el DropDownList en Create/Edit)
        public async Task<IEnumerable<Cliente>> GetAllClientesAsync()
        {
            return await _context.Cliente.ToListAsync();
        }
    }
}
