using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IOtRepuestoRepositorio
    {
        IQueryable<OtRepuesto> Query();
        Task<List<OtRepuesto>> ObtenerTodosAsync();
        Task<List<OtRepuesto>> ObtenerPorOTAsync(int otId);
        Task<(bool ok, string mensaje)> UsarRepuestoAsync(
            int otId,
            int repuestoId,
            int empleadoId,
            int cantidad);
        Task EliminarAsync(int id);
    }
}
