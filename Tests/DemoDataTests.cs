using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using TallerBecerraAguilera.Controllers;
using TallerBecerraAguilera.Controllers.Api;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Services;
using Xunit;

namespace TallerBecerraAguilera.Tests;

public class DemoDataTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;
    private readonly string _tempWebRoot;

    public DemoDataTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ApplicationDbContext(options);
        _context.Database.EnsureCreated();

        _tempWebRoot = Path.Combine(Path.GetTempPath(), "taller-demo-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_tempWebRoot, "uploads", "avatars"));
        File.WriteAllBytes(Path.Combine(_tempWebRoot, "uploads", "avatars", "default.jpg"), new byte[] { 1, 2, 3 });
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
        if (Directory.Exists(_tempWebRoot))
        {
            try { Directory.Delete(_tempWebRoot, recursive: true); } catch { }
        }
    }

    private DemoDataService CreateService(bool demoEnabled = true)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DemoMode:Enabled"] = demoEnabled ? "true" : "false",
                ["SeedAdmin:Email"] = "admin@taller.com",
                ["SeedAdmin:Password"] = "Admin123!",
                ["SeedEmpleado:Email"] = "empleado@taller.com",
                ["SeedEmpleado:Password"] = "Mec123!"
            })
            .Build();

        return new DemoDataService(
            _context,
            new PasswordHasher<Usuario>(),
            config,
            new FakeWebHostEnvironment(_tempWebRoot),
            NullLogger<DemoDataService>.Instance);
    }

    [Fact]
    public async Task SeedAsync_DejaConteosEsperados_YCumpleTodosLosInvariantes()
    {
        var service = CreateService(demoEnabled: true);

        var summary = await service.SeedAsync("test-admin");

        // Conteos suficientes para >= 3 páginas en cada listado paginado
        Assert.Equal(22, summary.Usuarios);
        Assert.Equal(22, summary.Empleados);
        Assert.Equal(24, summary.Clientes);
        Assert.Equal(25, summary.Vehiculos);
        Assert.Equal(6, summary.Proveedores);
        Assert.Equal(28, summary.Repuestos);
        Assert.Equal(22, summary.Herramientas);
        Assert.Equal(4, summary.ImagenesHerramienta);
        Assert.Equal(22, summary.OrdenesTrabajo);
        Assert.Equal(24, summary.OtRepuestos);
        Assert.Equal(22, summary.OtHerramientas);
        Assert.Equal(22, summary.PedidosRepuesto);
        Assert.Equal(32, summary.DetallesPedidoRepuesto);

        // Invariante 1: sin stock negativo, patentes y emails únicos
        Assert.False(await _context.Repuesto.AnyAsync(r => r.cantidadStock < 0));
        var patentes = await _context.Vehiculo.Select(v => v.patente).ToListAsync();
        Assert.Equal(patentes.Count, patentes.Distinct().Count());
        var emails = await _context.Usuario.Select(u => u.email).ToListAsync();
        Assert.Equal(emails.Count, emails.Distinct().Count());

        // Invariante 2: Empleados 1 y 2 vinculados a sus usuarios (y 3 al segundo mecánico, 4+ sin usuario)
        var emp1 = await _context.Empleado.Include(e => e.Usuario).FirstAsync(e => e.Id == 1);
        var emp2 = await _context.Empleado.Include(e => e.Usuario).FirstAsync(e => e.Id == 2);
        var emp3 = await _context.Empleado.Include(e => e.Usuario).FirstAsync(e => e.Id == 3);
        var emp4 = await _context.Empleado.FirstAsync(e => e.Id == 4);
        Assert.Equal("admin@taller.com", emp1.Usuario!.email);
        Assert.Equal("empleado@taller.com", emp2.Usuario!.email);
        Assert.Equal("mecanico2@taller.com", emp3.Usuario!.email);
        Assert.Null(emp4.UsuarioId);

        // Invariante 3: cada herramienta EnUso tiene exactamente 1 préstamo abierto; las demás 0
        var herramientas = await _context.Herramienta.ToListAsync();
        var prestamosAbiertos = await _context.OtHerramienta
            .Where(p => p.fecha_devolucion == null)
            .ToListAsync();

        foreach (var h in herramientas)
        {
            var abiertos = prestamosAbiertos.Count(p => p.herramienta_id == h.Id);
            if (h.Estado == EstadoHerramienta.EnUso)
                Assert.Equal(1, abiertos);
            else
                Assert.Equal(0, abiertos);
        }

        // Invariante 4: pedidos Recibido tienen cantidad_recibida == cantidad_solicitada
        var pedidosRecibidos = await _context.PedidoRepuesto
            .Include(p => p.Detalles)
            .Where(p => p.Estado == EstadoPedido.Recibido)
            .ToListAsync();
        Assert.NotEmpty(pedidosRecibidos);
        Assert.All(pedidosRecibidos, p =>
            Assert.All(p.Detalles, d => Assert.Equal(d.cantidad_solicitada, d.cantidad_recibida)));

        // Invariante 5: contadores del panel > 0, repuesto sin proveedor y >= 3 con stock <= 5
        var otRepo = new OrdenTrabajoRepositorio(_context);
        Assert.True(await otRepo.GetStockCriticoCountAsync() > 0);
        var conteosEstado = (await otRepo.GetConteoPorEstadoAsync()).ToDictionary(x => x.Estado, x => x.Cantidad);
        Assert.True(conteosEstado[EstadoOrden.Pendiente] > 0);
        Assert.True(conteosEstado[EstadoOrden.EnReparacion] > 0);
        Assert.True(conteosEstado[EstadoOrden.Finalizada] > 0);
        Assert.True(conteosEstado[EstadoOrden.Entregada] > 0);
        Assert.True(await _context.Repuesto.CountAsync(r => r.cantidadStock <= 5) >= 3);
        Assert.True(await _context.Repuesto.AnyAsync(r => r.proveedorId == null));

        // Imágenes generadas en disco
        var imgs = await _context.ImagenHerramienta.ToListAsync();
        Assert.Equal(4, imgs.Count);
        foreach (var img in imgs)
        {
            var diskPath = Path.Combine(_tempWebRoot, img.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(diskPath));
        }
    }

    [Fact]
    public async Task SeedAsync_Y_ResetAsync_DosVecesSeguidas_DejanMismoResultado_YLimpianArchivos()
    {
        var service = CreateService(demoEnabled: true);

        var s1 = await service.SeedAsync("admin@taller.com");
        var s2 = await service.SeedAsync("admin@taller.com");
        Assert.Equal(s1.Clientes, s2.Clientes);
        Assert.Equal(s1.OrdenesTrabajo, s2.OrdenesTrabajo);

        // Crear archivos huérfanos para verificar que ResetAsync los elimina pero conserva default.jpg
        var orphanHerr = Path.Combine(_tempWebRoot, "uploads", "herramienta", "huerfano.png");
        var orphanAvatar = Path.Combine(_tempWebRoot, "uploads", "avatars", "subido.jpg");
        await File.WriteAllBytesAsync(orphanHerr, new byte[] { 9, 9 });
        await File.WriteAllBytesAsync(orphanAvatar, new byte[] { 8, 8 });

        var r1 = await service.ResetAsync("admin@taller.com");
        var r2 = await service.ResetAsync("admin@taller.com");

        Assert.Equal(r1.Usuarios, r2.Usuarios);
        Assert.Equal(r1.Empleados, r2.Empleados);
        Assert.Equal(r1.Clientes, r2.Clientes);
        Assert.Equal(r1.Vehiculos, r2.Vehiculos);
        Assert.Equal(r1.Repuestos, r2.Repuestos);
        Assert.Equal(r1.OrdenesTrabajo, r2.OrdenesTrabajo);
        Assert.Equal(r1.DetallesPedidoRepuesto, r2.DetallesPedidoRepuesto);

        Assert.False(File.Exists(orphanHerr));
        Assert.False(File.Exists(orphanAvatar));
        Assert.True(File.Exists(Path.Combine(_tempWebRoot, "uploads", "avatars", "default.jpg")));

        var emp1 = await _context.Empleado.FirstAsync(e => e.Id == 1);
        var emp2 = await _context.Empleado.FirstAsync(e => e.Id == 2);
        Assert.Equal("Martín", emp1.Nombre);
        Assert.Equal("Lucas", emp2.Nombre);
    }

    [Fact]
    public async Task DemoModeDeshabilitado_ControladoresRetornan404_YServicioRechaza()
    {
        var service = CreateService(demoEnabled: false);

        var mvc = new DemoController(service, NullLogger<DemoController>.Instance);
        Assert.IsType<NotFoundResult>(await mvc.Index(CancellationToken.None));
        Assert.IsType<NotFoundResult>(await mvc.Reset("RESETEAR", CancellationToken.None));

        var api = new DemoApiController(service, NullLogger<DemoApiController>.Instance);
        var apiResult = await api.Reset(CancellationToken.None);
        Assert.IsType<NotFoundResult>(apiResult.Result);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ResetAsync("admin@taller.com"));
    }

    [Fact]
    public void EndpointsDemo_RestringenPorRolAdministrador_YAntiforgery()
    {
        var mvcAuth = typeof(DemoController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(mvcAuth);
        Assert.Equal("Administrador", mvcAuth!.Roles);

        var resetMethod = typeof(DemoController).GetMethod(nameof(DemoController.Reset))!;
        Assert.NotNull(resetMethod.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(resetMethod.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());

        var apiAuth = typeof(DemoApiController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(apiAuth);
        Assert.Equal("Administrador", apiAuth!.Roles);
        Assert.Equal(JwtBearerDefaults.AuthenticationScheme, apiAuth.AuthenticationSchemes);
    }

    [Fact]
    public async Task DemoController_ResetSinPalabraExacta_RechazaYNoModificaDatos()
    {
        var service = CreateService(demoEnabled: true);
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, "admin@taller.com"),
                new Claim(ClaimTypes.Role, "Administrador")
            }, "TestAuth"))
        };
        var mvc = new DemoController(service, NullLogger<DemoController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new FakeTempDataProvider())
        };

        var result = await mvc.Reset("borrar", CancellationToken.None);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(DemoController.Index), redirect.ActionName);
        Assert.NotNull(mvc.TempData["Error"]);
        Assert.Equal(0, await _context.Cliente.CountAsync());
    }

    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public FakeWebHostEnvironment(string webRootPath) => WebRootPath = webRootPath;
        public string ApplicationName { get; set; } = "TallerBecerraAguilera.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
