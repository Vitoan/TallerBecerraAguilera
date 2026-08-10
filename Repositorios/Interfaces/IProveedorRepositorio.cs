using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IProveedorRepositorio
    {
        IQueryable<Proveedor> Query();
        Task<IEnumerable<Proveedor>> GetAllAsync();
        Task<Proveedor?> GetByIdAsync(int id);
        Task<Proveedor?> GetByNameAsync(string nombre);
        Task AddAsync(Proveedor proveedor);
        Task UpdateAsync(Proveedor proveedor);
        Task DeleteAsync(int id);
    }
}
