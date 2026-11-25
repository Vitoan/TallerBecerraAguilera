using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IEmpleadoRepositorio
    {
        IQueryable<Empleado> Query();
        Task<IEnumerable<Empleado>> GetAllAsync();
        Task<Empleado?> GetByIdAsync(int id);
        Task<Empleado?> GetByUsuarioIdAsync(int usuarioId);
        Task AddAsync(Empleado empleado);
        Task UpdateAsync(Empleado empleado);
        Task<(bool ok, string mensaje)> DeleteAsync(int id);
        Task<PaginatedList<Empleado>> GetAllPaginatedAsync(int pageIndex, int pageSize);
    }
}
