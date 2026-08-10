using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;

namespace TallerBecerraAguilera.Repositorios
{
    public class DetallePedidoRepuestoRepositorio : IDetallePedidoRepuestoRepositorio
    {
        private readonly ApplicationDbContext _context;
        private readonly IRepuestoRepositorio _repuestoRepo;

        public DetallePedidoRepuestoRepositorio(ApplicationDbContext context, IRepuestoRepositorio repuestoRepo)
        {
            _context = context;
            _repuestoRepo = repuestoRepo;
        }

        public async Task<IEnumerable<DetallePedidoRepuesto>> GetByPedidoIdAsync(int pedidoId)
        {
            return await _context.DetallePedidoRepuesto
                .Where(p => p.pedido_id == pedidoId)
                .Include(p => p.Repuesto)
                .ToListAsync();
        }

        public async Task AddAsync(DetallePedidoRepuesto item)
        {
            _context.DetallePedidoRepuesto.Add(item);
            await _context.SaveChangesAsync();
        }

        // NUEVO: Eliminar un detalle del pedido
        public async Task DeleteAsync(int pedidoId, int repuestoId)
        {
            Console.WriteLine($"Delete pedidoId={pedidoId}, repuestoId={repuestoId}");
            var item = await _context.DetallePedidoRepuesto
                .FirstOrDefaultAsync(p => p.pedido_id == pedidoId && p.repuesto_id == repuestoId);

            if (item != null)
            {
                _context.DetallePedidoRepuesto.Remove(item);
                await _context.SaveChangesAsync();
            }
        }

        public async Task RecibirRepuestoAsync(int pedidoId, int repuestoId, int cantidad)
        {
            var item = await _context.DetallePedidoRepuesto
                .FirstOrDefaultAsync(p => p.pedido_id == pedidoId && p.repuesto_id == repuestoId);

            if (item != null)
            {
                item.cantidad_recibida += cantidad;
                await _context.SaveChangesAsync();
                await _repuestoRepo.AumentarStockAsync(repuestoId, cantidad);
            }
        }

        public async Task<IEnumerable<Repuesto>> GetAllRepuestosAsync()
        {
            return await _context.Repuesto.OrderBy(r => r.descripcion).ToListAsync();
        }
    }
}
