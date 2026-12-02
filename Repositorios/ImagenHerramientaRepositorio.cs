using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Helpers;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;

namespace TallerBecerraAguilera.Repositorios
{
    public class ImagenHerramientaRepositorio : IImagenHerramientaRepositorio
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ImagenHerramientaRepositorio(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task GuardarAsync(ImagenHerramienta imagen)
        {
            if (imagen.Archivo != null)
            {
                imagen.Url = await ImagenHelper.GuardarAsync(imagen.Archivo, _env.WebRootPath, "herramienta");
            }

            _context.ImagenHerramienta.Add(imagen);
            await _context.SaveChangesAsync();
        }

        public async Task<List<ImagenHerramienta>> ObtenerPorHerramientaAsync(int herramientaId)
        {
            return await _context.ImagenHerramienta
                .Where(x => x.HerramientaId == herramientaId)
                .ToListAsync();
        }

        public async Task EliminarAsync(int id)
        {
            var img = await _context.ImagenHerramienta.FindAsync(id);
            if (img == null) return;

            BorrarArchivosFisicos([img]);

            _context.ImagenHerramienta.Remove(img);
            await _context.SaveChangesAsync();
        }

        public void BorrarArchivosFisicos(IEnumerable<ImagenHerramienta> imagenes)
        {
            foreach (var img in imagenes)
            {
                ImagenHelper.Borrar(img.Url, _env.WebRootPath);
            }
        }
    }
}

