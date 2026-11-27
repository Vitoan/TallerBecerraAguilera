using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IOtHerramientaRepositorio
    {
        IQueryable<OtHerramienta> Query();
        Task<List<OtHerramienta>> ObtenerPorOTAsync(int otId);
        Task<OtHerramienta?> ObtenerPorIdAsync(int id);
        Task CrearAsync(OtHerramienta entidad);
        Task<(bool ok, string mensaje)> PrestarHerramientaAsync(OtHerramienta entidad);
        Task EliminarAsync(int id);
        Task<List<OtHerramienta>> ObtenerPorEmpleado(int empleadoId);
        Task<List<OtHerramienta>> ObtenerPendientesPorEmpleado(int empleadoId);
        Task<bool> DevolverHerramienta(int id, int empleadoId);
    }
}
