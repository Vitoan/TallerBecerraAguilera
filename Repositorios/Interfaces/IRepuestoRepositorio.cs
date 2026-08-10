using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IRepuestoRepositorio
    {
        IQueryable<Repuesto> Query();
        Task<IEnumerable<Repuesto>> GetAllAsync();
        Task<Repuesto?> GetByIdAsync(int id);
        Task AddAsync(Repuesto repuesto);
        Task UpdateAsync(Repuesto repuesto);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
        Task<int> ContarStockCritico();
        Task AumentarStockAsync(int repuestoId, int cantidad);
        Task DescontarStockAsync(int repuestoId, int cantidad);
    }
}
