using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IUsuarioRepositorio
    {
        IQueryable<Usuario> Query();
        Task<List<Usuario>> ObtenerTodos();
        Task<Usuario?> ObtenerPorEmail(string email);
        Task<Usuario?> ObtenerPorId(int id);
        Task Crear(Usuario user);
        Task Actualizar(Usuario user);
        Task Eliminar(int id);
    }
}
