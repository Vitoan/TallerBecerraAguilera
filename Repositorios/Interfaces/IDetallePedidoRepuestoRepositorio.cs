using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IDetallePedidoRepuestoRepositorio
    {
        Task<IEnumerable<DetallePedidoRepuesto>> GetByPedidoIdAsync(int pedidoId);
        Task AddAsync(DetallePedidoRepuesto item);
        Task DeleteAsync(int pedidoId, int repuestoId);
        Task RecibirRepuestoAsync(int pedidoId, int repuestoId, int cantidad);
        Task<IEnumerable<Repuesto>> GetAllRepuestosAsync();
    }
}
