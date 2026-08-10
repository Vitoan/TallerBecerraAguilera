using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IPedidoRepuestoRepositorio
    {
        Task<IEnumerable<PedidoRepuesto>> GetAllAsync();
        Task<PedidoRepuesto?> GetByIdAsync(int id);
        Task<int> AddAsync(PedidoRepuesto pedido);
        Task UpdateAsync(PedidoRepuesto pedido);
        Task CambiarEstadoAsync(int pedidoId, EstadoPedido estado);
        IQueryable<PedidoRepuesto> Query();
    }
}
