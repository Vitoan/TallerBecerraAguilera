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
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var pedido = await _context.PedidoRepuesto
                    .Include(p => p.Detalles)
                        .ThenInclude(d => d.Repuesto)
                    .FirstOrDefaultAsync(p => p.Id == pedidoId);

                if (pedido == null || pedido.Estado != EstadoPedido.Pendiente || estado == EstadoPedido.Pendiente)
                    return;

                if (estado == EstadoPedido.Recibido)
                {
                    foreach (var detalle in pedido.Detalles)
                    {
                        detalle.cantidad_recibida = detalle.cantidad_solicitada;
                        if (detalle.Repuesto != null)
                        {
                            detalle.Repuesto.cantidadStock += detalle.cantidad_solicitada;
                            detalle.Repuesto.updated_at = DateTime.Now;
                        }
                    }
                }

                pedido.Estado = estado;
                pedido.Updated_at = DateTime.Now;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public IQueryable<PedidoRepuesto> Query()
        {
            return _context.PedidoRepuesto
                .AsNoTracking()
                .Include(p => p.Proveedor)
                .Include(p => p.Empleado);
        }
    }
}

