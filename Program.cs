using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Hubs;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Services;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// 1. Configuración de la Base de Datos (MySQL)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")!));

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();

// 2. Inyección de Dependencias (Repositorios)
builder.Services.AddScoped<IOrdenTrabajoRepositorio, OrdenTrabajoRepositorio>();
builder.Services.AddScoped<IClienteRepositorio, ClienteRepositorio>();
builder.Services.AddScoped<IVehiculoRepositorio, VehiculoRepositorio>();
builder.Services.AddScoped<IHerramientaRepositorio, HerramientaRepositorio>();
builder.Services.AddScoped<IRepuestoRepositorio, RepuestoRepositorio>();
builder.Services.AddScoped<IPedidoRepuestoRepositorio, PedidoRepuestoRepositorio>();
builder.Services.AddScoped<IDetallePedidoRepuestoRepositorio, DetallePedidoRepuestoRepositorio>();
builder.Services.AddScoped<IProveedorRepositorio, ProveedorRepositorio>();
builder.Services.AddScoped<IEmpleadoRepositorio, EmpleadoRepositorio>();
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<IImagenHerramientaRepositorio, ImagenHerramientaRepositorio>();
builder.Services.AddScoped<IOtHerramientaRepositorio, OtHerramientaRepositorio>();
builder.Services.AddScoped<IOtRepuestoRepositorio, OtRepuestoRepositorio>();

// Servicio para Hashing de Contraseñas y Datos de Demo
builder.Services.AddScoped<PasswordHasher<Usuario>>();
builder.Services.AddScoped<IDemoDataService, DemoDataService>();

// 3. Configuración de Políticas de Autorización
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// 4. Configuración de Autenticación (Cookies + JWT)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Usuario/Login";
        options.LogoutPath = "/Usuario/Logout";
        options.AccessDeniedPath = "/Home/Restringido";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    })
    .AddJwtBearer(options =>
    {
        var secret = configuration["TokenAuthentication:SecretKey"];
        if (string.IsNullOrEmpty(secret))
            throw new Exception("Falta configurar 'TokenAuthentication:SecretKey' (usá dotnet user-secrets o la variable de entorno TokenAuthentication__SecretKey).");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuration["TokenAuthentication:Issuer"],
            ValidAudience = configuration["TokenAuthentication:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
        };
    });

var app = builder.Build();

// Pipeline de Manejo de Errores
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// =========================================================================
// 🚀 INICIALIZACIÓN DE DATOS (USUARIOS DE PRUEBA: ADMIN Y EMPLEADO)
// =========================================================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    var hasher = services.GetRequiredService<PasswordHasher<Usuario>>();

    // Aplica migraciones pendientes si las hay
    db.Database.Migrate();

    // 1. Usuario Administrador
    var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@taller.com";
    var adminPassword = configuration["SeedAdmin:Password"] ?? "Admin123!";
    var admin = db.Set<Usuario>().FirstOrDefault(u => u.email == adminEmail);

    if (admin == null)
    {
        admin = new Usuario
        {
            email = adminEmail,
            rol = "Administrador",
            avatar_path = "/uploads/avatars/default.jpg",
            created_at = DateTime.Now,
            updated_at = DateTime.Now
        };
        admin.password_hash = hasher.HashPassword(admin, adminPassword);
        db.Set<Usuario>().Add(admin);
        db.SaveChanges();

        // Vincular al Empleado #1 si existe y no tiene usuario asignado
        var empAdmin = db.Set<Empleado>().FirstOrDefault(e => e.Id == 1 && e.UsuarioId == null);
        if (empAdmin != null)
        {
            empAdmin.UsuarioId = admin.id;
            db.SaveChanges();
        }
        Console.WriteLine($"[SISTEMA] Usuario Admin creado. Email: {adminEmail}");
    }

    // 2. Usuario Empleado (Mecánico)
    var empEmail = configuration["SeedEmpleado:Email"] ?? "empleado@taller.com";
    var empPassword = configuration["SeedEmpleado:Password"] ?? "Mec123!";
    var empUser = db.Set<Usuario>().FirstOrDefault(u => u.email == empEmail);

    if (empUser == null)
    {
        empUser = new Usuario
        {
            email = empEmail,
            rol = "Empleado",
            avatar_path = "/uploads/avatars/default.jpg",
            created_at = DateTime.Now,
            updated_at = DateTime.Now
        };
        empUser.password_hash = hasher.HashPassword(empUser, empPassword);
        db.Set<Usuario>().Add(empUser);
        db.SaveChanges();

        // Vincular al Empleado #2 si existe y no tiene usuario asignado
        var empMecanico = db.Set<Empleado>().FirstOrDefault(e => e.Id == 2 && e.UsuarioId == null);
        if (empMecanico != null)
        {
            empMecanico.UsuarioId = empUser.id;
            db.SaveChanges();
        }
        Console.WriteLine($"[SISTEMA] Usuario Empleado creado. Email: {empEmail}");
    }
}
// =========================================================================

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // <- Importante: Identifica QUIÉN es el usuario
app.UseAuthorization();  // <- Importante: Verifica QUÉ puede hacer

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<TallerHub>("/tallerHub");

app.Run();
