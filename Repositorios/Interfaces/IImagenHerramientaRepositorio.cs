using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Repositorios.Interfaces
{
    public interface IImagenHerramientaRepositorio
    {
        Task GuardarAsync(ImagenHerramienta imagen);
        Task<List<ImagenHerramienta>> ObtenerPorHerramientaAsync(int herramientaId);
        Task EliminarAsync(int id);
        void BorrarArchivosFisicos(IEnumerable<ImagenHerramienta> imagenes);
    }
}
