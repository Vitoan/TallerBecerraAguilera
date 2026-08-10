using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IRepositorioBase<T> where T : class
    {
        Task<List<T>> ListarTodo();
        Task<T?> ObtenerPorId(int id);
        Task Agregar(T entidad);
        void Actualizar(T entidad);
        void Eliminar(T entidad);
        Task<bool> Guardar();
    }
}
