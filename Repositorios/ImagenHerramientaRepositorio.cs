using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Data;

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
                const long maxBytes = 5 * 1024 * 1024;
                var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(imagen.Archivo.FileName).ToLowerInvariant();

                if (imagen.Archivo.Length <= 0 || imagen.Archivo.Length > maxBytes || !extensionesPermitidas.Contains(extension))
                    throw new InvalidOperationException("Solo se permiten imágenes JPG, PNG o WEBP de hasta 5 MB.");

                string carpeta = Path.Combine(_env.WebRootPath, "uploads", "herramienta");
                Directory.CreateDirectory(carpeta);

                string nombreArchivo = Guid.NewGuid() + extension;
                string ruta = Path.Combine(carpeta, nombreArchivo);

                using (var stream = new FileStream(ruta, FileMode.Create))
                {
                    await imagen.Archivo.CopyToAsync(stream);
                }

                imagen.Url = "/uploads/herramienta/" + nombreArchivo;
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

            BorrarArchivosFisicos(new[] { img });

            _context.ImagenHerramienta.Remove(img);
            await _context.SaveChangesAsync();
        }

        public void BorrarArchivosFisicos(IEnumerable<ImagenHerramienta> imagenes)
        {
            foreach (var img in imagenes)
            {
                if (string.IsNullOrWhiteSpace(img.Url)) continue;
                string rutaFisica = Path.Combine(_env.WebRootPath, img.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(rutaFisica))
                    File.Delete(rutaFisica);
            }
        }
    }
}

