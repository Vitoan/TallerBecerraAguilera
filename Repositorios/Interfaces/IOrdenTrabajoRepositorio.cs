using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IOrdenTrabajoRepositorio
    {
        IQueryable<OrdenTrabajo> Query();
        Task<Empleado?> GetEmpleadoByUserIdAsync(int usuarioId);
        Task<List<OrdenTrabajo>> GetAllAsync();
        Task<OrdenTrabajo?> GetByIdAsync(int id);
        Task AddAsync(OrdenTrabajo ot);
        Task UpdateAsync(OrdenTrabajo ot);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
        Task<List<Vehiculo>> BuscarVehiculosAsync(string? term);
        Task<List<Empleado>> BuscarEmpleadosAsync(string? term);
        Task<int> GetCountByEstadoAsync(EstadoOrden estado);
        Task<int> GetStockCriticoCountAsync();
        Task<int> GetCountByEmpleadoAndEstadoAsync(int empleadoId, EstadoOrden estado);
        Task<List<OrdenTrabajo>> GetByEmpleadoAsync(int empleadoId);
        Task<PaginatedList<OrdenTrabajo>> GetByEmpleadoPaginatedAsync(int empleadoId, int pageIndex, int pageSize);
        Task<List<OrdenTrabajo>> ObtenerPorEmpleadoYEstadoAsync(int empleadoId, EstadoOrden estado);
        Task<List<OrdenTrabajo>> GetEntregadasDesdeAsync(DateTime desde);
        Task<List<(EstadoOrden Estado, int Cantidad)>> GetConteoPorEstadoAsync();
    }
}
