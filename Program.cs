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

// Base de datos (MySQL / MariaDB)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")!));

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();

// Repositorios y servicios (Scoped)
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

builder.Services.AddScoped<PasswordHasher<Usuario>>();
builder.Services.AddScoped<IDemoDataService, DemoDataService>();

// Autorización: toda la app exige usuario autenticado salvo [AllowAnonymous]
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Autenticación: Cookies para MVC + JWT Bearer para la API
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

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

DbInitializer.Initialize(app.Services, configuration, app.Logger);

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<TallerHub>("/tallerHub");

app.Run();
