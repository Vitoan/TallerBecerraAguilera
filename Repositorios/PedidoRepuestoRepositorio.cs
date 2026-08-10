using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;

namespace TallerBecerraAguilera.Repositorios
{
    public class PedidoRepuestoRepositorio : IPedidoRepuestoRepositorio
    {
        private readonly ApplicationDbContext _context;

        public PedidoRepuestoRepositorio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<PedidoRepuesto>> GetAllAsync()
        {
            return await _context.PedidoRepuesto.ToListAsync();
        }

        public async Task<PedidoRepuesto?> GetByIdAsync(int id)
        {
            return await _context.PedidoRepuesto
            .Include(p => p.Proveedor)
            .Include(p => p.Empleado)
            .Include(p => p.Detalles) // Carga los detalles
                .ThenInclude(d => d.Repuesto) // Carga el repuesto de cada detalle
            .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<int> AddAsync(PedidoRepuesto pedido)
        {
            _context.PedidoRepuesto.Add(pedido);
            await _context.SaveChangesAsync();
            return pedido.Id;
        }

        public async Task UpdateAsync(PedidoRepuesto pedido)
        {
            _context.PedidoRepuesto.Update(pedido);
            await _context.SaveChangesAsync();
        }

        public async Task CambiarEstadoAsync(int pedidoId, EstadoPedido estado)
        {
            var pedido = await _context.PedidoRepuesto.FindAsync(pedidoId);
            if (pedido != null)
            {
                pedido.Estado = estado;
                await _context.SaveChangesAsync();
            }
        }

        public IQueryable<PedidoRepuesto> Query()
        {
            return _context.PedidoRepuesto
                .Include(p => p.Proveedor)
                .Include(p => p.Empleado)
                .AsQueryable();
        }
    }
}

