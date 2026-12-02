using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Data
{
    public static class DbInitializer
    {
        public static void Initialize(IServiceProvider serviceProvider, IConfiguration configuration, ILogger logger)
        {
            using var scope = serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<Usuario>>();

            db.Database.Migrate();

            CrearUsuarioSiNoExiste(
                db, hasher, logger,
                email: configuration["SeedAdmin:Email"] ?? "admin@taller.com",
                password: configuration["SeedAdmin:Password"] ?? "Admin123!",
                rol: "Administrador",
                empleadoIdInicial: 1);

            CrearUsuarioSiNoExiste(
                db, hasher, logger,
                email: configuration["SeedEmpleado:Email"] ?? "empleado@taller.com",
                password: configuration["SeedEmpleado:Password"] ?? "Mec123!",
                rol: "Empleado",
                empleadoIdInicial: 2);
        }

        private static void CrearUsuarioSiNoExiste(
            ApplicationDbContext db,
            PasswordHasher<Usuario> hasher,
            ILogger logger,
            string email,
            string password,
            string rol,
            int empleadoIdInicial)
        {
            if (db.Set<Usuario>().Any(u => u.email == email))
                return;

            var usuario = new Usuario
            {
                email = email,
                rol = rol,
                avatar_path = "/uploads/avatars/default.jpg",
                created_at = DateTime.Now,
                updated_at = DateTime.Now
            };
            usuario.password_hash = hasher.HashPassword(usuario, password);

            db.Set<Usuario>().Add(usuario);
            db.SaveChanges();

            var empleado = db.Set<Empleado>().FirstOrDefault(e => e.Id == empleadoIdInicial && e.UsuarioId == null);
            if (empleado != null)
            {
                empleado.UsuarioId = usuario.id;
                db.SaveChanges();
            }

            logger.LogInformation("Usuario inicial creado: {Email} ({Rol})", email, rol);
        }
    }
}
