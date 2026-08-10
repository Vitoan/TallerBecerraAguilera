using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IHerramientaRepositorio
    {
        Task<IEnumerable<Herramienta>> GetAllAsync();
        Task<Herramienta?> GetByIdAsync(int id);
        Task AddAsync(Herramienta herramienta);
        Task UpdateAsync(Herramienta herramienta);
        Task<(bool ok, string mensaje)> DeleteAsync(int id);
        IQueryable<Herramienta> Query();
    }
}
