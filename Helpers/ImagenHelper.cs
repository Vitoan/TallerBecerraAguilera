namespace TallerBecerraAguilera.Helpers
{
    public static class ImagenHelper
    {
        private const long MaxBytes = 5 * 1024 * 1024;
        private static readonly string[] ExtensionesPermitidas = [".jpg", ".jpeg", ".png", ".webp"];

        public static bool EsImagenValida(IFormFile? archivo)
        {
            if (archivo == null || archivo.Length <= 0 || archivo.Length > MaxBytes)
                return false;

            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!ExtensionesPermitidas.Contains(extension))
                return false;

            Span<byte> header = stackalloc byte[12];
            using var stream = archivo.OpenReadStream();
            int leidos = stream.Read(header);
            if (leidos < 4)
                return false;

            return extension switch
            {
                ".jpg" or ".jpeg" => leidos >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => leidos >= 8
                    && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
                ".webp" => leidos >= 12
                    && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                    && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
                _ => false
            };
        }

        public static async Task<string> GuardarAsync(IFormFile archivo, string webRootPath, string subcarpeta)
        {
            if (!EsImagenValida(archivo))
                throw new InvalidOperationException("Solo se permiten imágenes JPG, PNG o WEBP válidas de hasta 5 MB.");

            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            var carpeta = Path.Combine(webRootPath, "uploads", subcarpeta);
            Directory.CreateDirectory(carpeta);

            var nombreArchivo = $"{Guid.NewGuid()}{extension}";
            var rutaFisica = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaFisica, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }

            return $"/uploads/{subcarpeta}/{nombreArchivo}";
        }

        public static void Borrar(string? rutaRelativa, string webRootPath, string? archivoProtegido = null)
        {
            if (string.IsNullOrWhiteSpace(rutaRelativa))
                return;

            if (!string.IsNullOrEmpty(archivoProtegido) &&
                rutaRelativa.EndsWith(archivoProtegido, StringComparison.OrdinalIgnoreCase))
                return;

            var rutaFisica = Path.Combine(webRootPath, rutaRelativa.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(rutaFisica))
                File.Delete(rutaFisica);
        }
    }
}
