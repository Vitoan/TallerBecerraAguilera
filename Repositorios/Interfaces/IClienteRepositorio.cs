using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IClienteRepositorio
    {
        IQueryable<Cliente> Query();
        Task<List<Cliente>> BuscarPorTerminoAsync(string term);
        Task<List<Cliente>> GetAllAsync();
        Task<Cliente?> GetByIdAsync(int id);
        Task<Cliente?> GetByDniAsync(string dni);
        Task<bool> ExistsAsync(int id);
        Task AddAsync(Cliente cliente);
        Task UpdateAsync(Cliente cliente);
        Task<(bool ok, string mensaje)> DeleteAsync(int id);
    }
}
