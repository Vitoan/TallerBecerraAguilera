using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TallerBecerraAguilera.Controllers;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Helpers;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using Xunit;

namespace TallerBecerraAguilera.Tests;

public class StockYPaginadoTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;

    public StockYPaginadoTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ApplicationDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private async Task<(Empleado emp, OrdenTrabajo ot, Repuesto rep)> SeedBasicoAsync(int stockInicial = 10)
    {
        var cliente = new Cliente { Nombre = "Juan", Apellido = "Perez", Dni = "12345678", Telefono = "111", Email = "j@test.com" };
        _context.Cliente.Add(cliente);
        await _context.SaveChangesAsync();

        var vehiculo = new Vehiculo { patente = "AB123CD", marca = "Ford", modelo = "Fiesta", anio = 2020, clienteId = cliente.Id };
        _context.Vehiculo.Add(vehiculo);

        var empleado = new Empleado { Nombre = "Carlos", Apellido = "Gomez", Telefono = "222" };
        _context.Empleado.Add(empleado);

        var proveedor = new Proveedor { Nombre = "Repuestos SA", Telefono = "333", Contacto = "Luis" };
        _context.Proveedor.Add(proveedor);
        await _context.SaveChangesAsync();

        var ot = new OrdenTrabajo { VehiculoId = vehiculo.id, EmpleadoId = empleado.Id, DescripcionFalla = "Frenos", Estado = EstadoOrden.EnReparacion };
        _context.OrdenTrabajo.Add(ot);

        var repuesto = new Repuesto { codigo = "R001", descripcion = "Filtro aceite", precioUnitario = 5000m, cantidadStock = stockInicial, stockMinimo = 2, proveedorId = proveedor.Id };
        _context.Repuesto.Add(repuesto);
        await _context.SaveChangesAsync();

        return (empleado, ot, repuesto);
    }

    [Fact]
    public async Task UsarRepuesto_ConStockSuficiente_DescuentaStock()
    {
        // Arrange
        var (emp, ot, rep) = await SeedBasicoAsync(stockInicial: 10);
        var repo = new OtRepuestoRepositorio(_context);

        // Act
        var (ok, _) = await repo.UsarRepuestoAsync(ot.Id, rep.id, emp.Id, 3);

        // Assert
        Assert.True(ok);
        var actualizado = await _context.Repuesto.FindAsync(rep.id);
        Assert.Equal(7, actualizado!.cantidadStock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(25)]
    public async Task UsarRepuesto_CantidadInvalidaOSinStock_RechazaSinModificarStock(int cantidad)
    {
        // Arrange
        var (emp, ot, rep) = await SeedBasicoAsync(stockInicial: 10);
        var repo = new OtRepuestoRepositorio(_context);

        // Act
        var (ok, _) = await repo.UsarRepuestoAsync(ot.Id, rep.id, emp.Id, cantidad);

        // Assert
        Assert.False(ok);
        var sinCambios = await _context.Repuesto.FindAsync(rep.id);
        Assert.Equal(10, sinCambios!.cantidadStock);
    }

    [Fact]
    public async Task CambiarEstadoPedido_ARecibido_SumaStockYNoDuplica()
    {
        // Arrange
        var (emp, _, rep) = await SeedBasicoAsync(stockInicial: 4);
        var pedido = new PedidoRepuesto
        {
            ProveedorId = rep.proveedorId!.Value,
            EmpleadoId = emp.Id,
            Estado = EstadoPedido.Pendiente
        };
        _context.PedidoRepuesto.Add(pedido);
        await _context.SaveChangesAsync();

        _context.DetallePedidoRepuesto.Add(new DetallePedidoRepuesto
        {
            pedido_id = pedido.Id,
            repuesto_id = rep.id,
            cantidad_solicitada = 6
        });
        await _context.SaveChangesAsync();

        var repo = new PedidoRepuestoRepositorio(_context);

        // Act
        await repo.CambiarEstadoAsync(pedido.Id, EstadoPedido.Recibido);
        await repo.CambiarEstadoAsync(pedido.Id, EstadoPedido.Recibido); // segundo llamado no debe duplicar

        // Assert
        var repActualizado = await _context.Repuesto.FindAsync(rep.id);
        var detActualizado = await _context.DetallePedidoRepuesto.FirstAsync(d => d.pedido_id == pedido.Id);
        Assert.Equal(10, repActualizado!.cantidadStock);
        Assert.Equal(6, detActualizado.cantidad_recibida);
    }

    [Fact]
    public async Task PaginatedList_CreateAsync_DevuelvePaginaCorrectaYTotalPages()
    {
        // Arrange
        for (int i = 1; i <= 12; i++)
            _context.Proveedor.Add(new Proveedor { Nombre = $"Proveedor {i:D2}", Telefono = "123", Contacto = $"Contacto {i}" });
        await _context.SaveChangesAsync();

        // Act
        var pagina2 = await PaginatedList<Proveedor>.CreateAsync(
            _context.Proveedor.AsNoTracking().OrderBy(p => p.Nombre),
            pageIndex: 2,
            pageSize: 5);

        // Assert
        Assert.Equal(5, pagina2.Count);
        Assert.Equal(3, pagina2.TotalPages);
        Assert.True(pagina2.HasPreviousPage);
        Assert.True(pagina2.HasNextPage);
        Assert.Equal("Proveedor 06", pagina2[0].Nombre);
    }

    [Fact]
    public async Task UsarRepuesto_MismoRepuestoDosVeces_AcumulaCantidadYDescuentaStock()
    {
        var (emp, ot, rep) = await SeedBasicoAsync(stockInicial: 10);
        var repo = new OtRepuestoRepositorio(_context);

        var (ok1, _) = await repo.UsarRepuestoAsync(ot.Id, rep.id, emp.Id, 2);
        var (ok2, _) = await repo.UsarRepuestoAsync(ot.Id, rep.id, emp.Id, 3);

        Assert.True(ok1);
        Assert.True(ok2);
        var reg = await _context.OtRepuesto.SingleAsync(x => x.ot_id == ot.Id && x.repuesto_id == rep.id);
        var actualizado = await _context.Repuesto.FindAsync(rep.id);
        Assert.Equal(5, reg.cantidad_usada);
        Assert.Equal(5, actualizado!.cantidadStock);
    }

    [Fact]
    public async Task PrestarHerramienta_DisponibleCambiaAEnUso_YRechazaSegundoPrestamo()
    {
        var (emp, ot, _) = await SeedBasicoAsync();
        var herr = new Herramienta { Codigo = "H001", Nombre = "Llave 10mm", Estado = EstadoHerramienta.Disponible };
        _context.Herramienta.Add(herr);
        await _context.SaveChangesAsync();

        var repo = new OtHerramientaRepositorio(_context);

        var (ok1, _) = await repo.PrestarHerramientaAsync(new OtHerramienta { ot_id = ot.Id, herramienta_id = herr.Id, empleado_id = emp.Id });
        var (ok2, _) = await repo.PrestarHerramientaAsync(new OtHerramienta { ot_id = ot.Id, herramienta_id = herr.Id, empleado_id = emp.Id });

        Assert.True(ok1);
        Assert.False(ok2);
        var herrDb = await _context.Herramienta.FindAsync(herr.Id);
        Assert.Equal(EstadoHerramienta.EnUso, herrDb!.Estado);
    }

    [Fact]
    public async Task DevolverHerramienta_OtroEmpleado_RechazaAntiIdor()
    {
        var (emp1, ot, _) = await SeedBasicoAsync();
        var emp2 = new Empleado { Nombre = "Pedro", Apellido = "Lopez", Telefono = "444" };
        var herr = new Herramienta { Codigo = "H002", Nombre = "Taladro", Estado = EstadoHerramienta.Disponible };
        _context.Empleado.Add(emp2);
        _context.Herramienta.Add(herr);
        await _context.SaveChangesAsync();

        var repo = new OtHerramientaRepositorio(_context);
        var prestamo = new OtHerramienta { ot_id = ot.Id, herramienta_id = herr.Id, empleado_id = emp1.Id };
        await repo.PrestarHerramientaAsync(prestamo);

        var devOtro = await repo.DevolverHerramienta(prestamo.id, emp2.Id);
        var devDueno = await repo.DevolverHerramienta(prestamo.id, emp1.Id);

        Assert.False(devOtro);
        Assert.True(devDueno);
        var herrDb = await _context.Herramienta.FindAsync(herr.Id);
        Assert.Equal(EstadoHerramienta.Disponible, herrDb!.Estado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task PaginatedList_CreateAsync_PageIndexMenorAUno_NormalizaAPaginaUno(int pageIndex)
    {
        for (int i = 1; i <= 4; i++)
            _context.Proveedor.Add(new Proveedor { Nombre = $"Prov {i}", Telefono = "123", Contacto = "A" });
        await _context.SaveChangesAsync();

        var pagina = await PaginatedList<Proveedor>.CreateAsync(
            _context.Proveedor.AsNoTracking().OrderBy(p => p.Nombre),
            pageIndex: pageIndex,
            pageSize: 2);

        Assert.Equal(1, pagina.PageIndex);
        Assert.Equal(2, pagina.Count);
        Assert.Equal(2, pagina.TotalPages);
    }

    [Fact]
    public async Task OrdenTrabajoDetails_OtroEmpleado_RetornaForbid_YDuenoRetornaView()
    {
        var (emp1, ot, _) = await SeedBasicoAsync();
        var user1 = new Usuario { email = "emp1@test.com", password_hash = "x", rol = "Empleado" };
        var user2 = new Usuario { email = "emp2@test.com", password_hash = "x", rol = "Empleado" };
        _context.Usuario.AddRange(user1, user2);
        await _context.SaveChangesAsync();

        emp1.UsuarioId = user1.id;
        var emp2 = new Empleado { Nombre = "Pedro", Apellido = "Lopez", Telefono = "444", UsuarioId = user2.id };
        _context.Empleado.Add(emp2);
        await _context.SaveChangesAsync();

        var controller = new OrdenTrabajoController(new OrdenTrabajoRepositorio(_context));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim("Id", user2.id.ToString()),
                    new Claim(ClaimTypes.Role, "Empleado")
                }, "Test"))
            }
        };

        var resAjeno = await controller.Details(ot.Id);
        Assert.IsType<ForbidResult>(resAjeno);

        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("Id", user1.id.ToString()),
            new Claim(ClaimTypes.Role, "Empleado")
        }, "Test"));

        var resDueno = await controller.Details(ot.Id);
        Assert.IsType<ViewResult>(resDueno);
    }

    [Fact]
    public async Task DetallePedidoCreate_PedidoRecibido_RechazaYNoInserta()
    {
        var (emp, _, rep) = await SeedBasicoAsync();
        var pedido = new PedidoRepuesto
        {
            ProveedorId = rep.proveedorId!.Value,
            EmpleadoId = emp.Id,
            Estado = EstadoPedido.Recibido
        };
        _context.PedidoRepuesto.Add(pedido);
        await _context.SaveChangesAsync();

        var controller = new DetallePedidoRepuestoController(
            new DetallePedidoRepuestoRepositorio(_context),
            new PedidoRepuestoRepositorio(_context),
            new RepuestoRepositorio(_context))
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new NoOpTempDataProvider())
        };

        var res = await controller.Create(new DetallePedidoRepuesto
        {
            pedido_id = pedido.Id,
            repuesto_id = rep.id,
            cantidad_solicitada = 3
        });

        Assert.IsType<RedirectToActionResult>(res);
        Assert.NotNull(controller.TempData["Error"]);
        Assert.Empty(await _context.DetallePedidoRepuesto.Where(d => d.pedido_id == pedido.Id).ToListAsync());
    }

    [Fact]
    public async Task EmpleadoEdit_PreservaUsuarioIdYCreatedAt()
    {
        var user = new Usuario { email = "mec@test.com", password_hash = "x", rol = "Empleado" };
        _context.Usuario.Add(user);
        await _context.SaveChangesAsync();

        var fechaOriginal = new DateTime(2025, 1, 15, 10, 0, 0);
        var emp = new Empleado
        {
            Nombre = "Carlos",
            Apellido = "Gomez",
            Dni = "30111222",
            Telefono = "111",
            UsuarioId = user.id,
            Created_at = fechaOriginal
        };
        _context.Empleado.Add(emp);
        await _context.SaveChangesAsync();

        var controller = new EmpleadoController(new EmpleadoRepositorio(_context));
        var res = await controller.Edit(emp.Id, new Empleado
        {
            Id = emp.Id,
            Nombre = "Carlos",
            Apellido = "Gomez",
            Dni = "30111222",
            Telefono = "999",
            UsuarioId = null // la vista Edit no envía UsuarioId
        });

        Assert.IsType<RedirectToActionResult>(res);
        var dbEmp = await _context.Empleado.FindAsync(emp.Id);
        Assert.Equal("999", dbEmp!.Telefono);
        Assert.Equal(user.id, dbEmp.UsuarioId);
        Assert.Equal(fechaOriginal, dbEmp.Created_at);
    }

    [Fact]
    public async Task OtRepuestoUsar_OtAjenaOCerrada_RechazaSinDescontarStock()
    {
        var (emp1, ot1, rep) = await SeedBasicoAsync(stockInicial: 10);
        var user1 = new Usuario { email = "m1@test.com", password_hash = "x", rol = "Empleado" };
        var user2 = new Usuario { email = "m2@test.com", password_hash = "x", rol = "Empleado" };
        _context.Usuario.AddRange(user1, user2);
        await _context.SaveChangesAsync();

        emp1.UsuarioId = user1.id;
        var emp2 = new Empleado { Nombre = "Pedro", Apellido = "Lopez", Telefono = "444", UsuarioId = user2.id };
        _context.Empleado.Add(emp2);
        await _context.SaveChangesAsync();

        var controller = new OtRepuestoController(
            new OtRepuestoRepositorio(_context),
            new RepuestoRepositorio(_context),
            new OrdenTrabajoRepositorio(_context))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim("Id", user2.id.ToString()),
                        new Claim(ClaimTypes.Role, "Empleado")
                    }, "Test"))
                }
            }
        };

        // emp2 intenta imputar repuesto en ot1 (de emp1)
        var resAjena = await controller.Usar(new OtRepuesto
        {
            ot_id = ot1.Id,
            repuesto_id = rep.id,
            cantidad_usada = 2
        });

        Assert.IsType<ViewResult>(resAjena);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal(10, (await _context.Repuesto.FindAsync(rep.id))!.cantidadStock);
    }

    [Fact]
    public async Task PedidoRepuestoEdit_PreservaFechaYEstado_YRechazaSiNoPendiente()
    {
        var (emp, _, rep) = await SeedBasicoAsync(stockInicial: 5);
        var prov2 = new Proveedor { Nombre = "Otro Prov", Telefono = "555", Contacto = "Ana" };
        _context.Proveedor.Add(prov2);
        await _context.SaveChangesAsync();

        var fechaOriginal = new DateTime(2025, 3, 10, 9, 30, 0);
        var pedido = new PedidoRepuesto
        {
            ProveedorId = rep.proveedorId!.Value,
            EmpleadoId = emp.Id,
            Fecha = fechaOriginal,
            Estado = EstadoPedido.Pendiente
        };
        _context.PedidoRepuesto.Add(pedido);
        await _context.SaveChangesAsync();

        var controller = new PedidoRepuestoController(
            new PedidoRepuestoRepositorio(_context),
            new ProveedorRepositorio(_context),
            new EmpleadoRepositorio(_context))
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new NoOpTempDataProvider())
        };

        // Intenta cambiar proveedor e inyectar Estado=Recibido y Fecha nueva por POST Edit
        var resEdit = await controller.Edit(pedido.Id, new PedidoRepuesto
        {
            Id = pedido.Id,
            ProveedorId = prov2.Id,
            EmpleadoId = emp.Id,
            Fecha = DateTime.Now.AddDays(5),
            Estado = EstadoPedido.Recibido
        });

        Assert.IsType<RedirectToActionResult>(resEdit);
        var dbPedido = await _context.PedidoRepuesto.FindAsync(pedido.Id);
        Assert.Equal(prov2.Id, dbPedido!.ProveedorId);
        Assert.Equal(EstadoPedido.Pendiente, dbPedido.Estado);
        Assert.Equal(fechaOriginal, dbPedido.Fecha);

        // Si el pedido ya está Recibido, POST Edit lo rechaza
        dbPedido.Estado = EstadoPedido.Recibido;
        await _context.SaveChangesAsync();

        var resCerrado = await controller.Edit(pedido.Id, new PedidoRepuesto
        {
            Id = pedido.Id,
            ProveedorId = rep.proveedorId!.Value,
            EmpleadoId = emp.Id
        });

        Assert.IsType<RedirectToActionResult>(resCerrado);
        Assert.NotNull(controller.TempData["Error"]);
        Assert.Equal(prov2.Id, (await _context.PedidoRepuesto.FindAsync(pedido.Id))!.ProveedorId);
    }

    [Fact]
    public async Task ClienteEdit_MismoDni_ActualizaSinErrorDeTracking()
    {
        var cliente = new Cliente { Nombre = "Juan", Apellido = "Perez", Dni = "20111222", Telefono = "111", Email = "j@test.com" };
        _context.Cliente.Add(cliente);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var controller = new ClienteController(new ClienteRepositorio(_context))
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new NoOpTempDataProvider())
        };

        var res = await controller.Edit(cliente.Id, new Cliente
        {
            Id = cliente.Id,
            Nombre = "Juan",
            Apellido = "Perez",
            Dni = "20111222",
            Telefono = "999",
            Email = "nuevo@test.com",
            Created_at = cliente.Created_at
        });

        Assert.IsType<RedirectToActionResult>(res);
        var dbCliente = await _context.Cliente.AsNoTracking().FirstAsync(c => c.Id == cliente.Id);
        Assert.Equal("999", dbCliente.Telefono);
        Assert.Equal("nuevo@test.com", dbCliente.Email);
    }

    [Fact]
    public async Task ProveedorUpdate_NombreDuplicado_RetornaBadRequest()
    {
        var p1 = new Proveedor { Nombre = "Prov Uno", Telefono = "111", Contacto = "A" };
        var p2 = new Proveedor { Nombre = "Prov Dos", Telefono = "222", Contacto = "B" };
        _context.Proveedor.AddRange(p1, p2);
        await _context.SaveChangesAsync();

        var controller = new ProveedorController(new ProveedorRepositorio(_context));
        var res = await controller.Update(new Proveedor { Id = p2.Id, Nombre = "Prov Uno", Telefono = "222", Contacto = "B" });

        var badReq = Assert.IsType<BadRequestObjectResult>(res);
        Assert.Contains("Ya existe otro proveedor", badReq.Value?.ToString());
    }

    [Fact]
    public async Task ReportesExportarCsv_RetornaCsvConEncabezadoYTotal()
    {
        var (emp, ot, rep) = await SeedBasicoAsync(stockInicial: 10);
        ot.Estado = EstadoOrden.Entregada;
        ot.HorasEstimadas = 2;
        ot.FechaIngreso = DateTime.Now;
        _context.OtRepuesto.Add(new OtRepuesto { ot_id = ot.Id, repuesto_id = rep.id, empleado_id = emp.Id, cantidad_usada = 1 });
        await _context.SaveChangesAsync();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Taller:PrecioHora"] = "15000" })
            .Build();

        var controller = new ReportesController(new OrdenTrabajoRepositorio(_context), config);
        var result = await controller.ExportarCsv();

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("text/csv; charset=utf-8", file.ContentType);
        var csv = Encoding.UTF8.GetString(file.FileContents);
        Assert.Contains("Mes;CantidadOTs;TotalEstimado", csv);
        Assert.Contains("35000.00", csv); // 2 * 15000 + 1 * 5000
    }

    [Fact]
    public void ImagenHelper_ValidaMagicBytes_RechazaTextoFalsoYAceptaPng()
    {
        var fakeBytes = Encoding.UTF8.GetBytes("esto no es un jpg real");
        using var fakeStream = new MemoryStream(fakeBytes);
        IFormFile fakeJpg = new FormFile(fakeStream, 0, fakeBytes.Length, "Archivo", "trucho.jpg");

        byte[] pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
        using var pngStream = new MemoryStream(pngBytes);
        IFormFile validPng = new FormFile(pngStream, 0, pngBytes.Length, "Archivo", "ok.png");

        Assert.False(ImagenHelper.EsImagenValida(fakeJpg));
        Assert.True(ImagenHelper.EsImagenValida(validPng));
    }

    [Fact]
    public void ClaimsPrincipalExtensions_TryGetUserId_ParseaCorrectamente()
    {
        var principalOk = new ClaimsPrincipal(new ClaimsIdentity([new Claim("Id", "42")], "Test"));
        var principalSinId = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.True(principalOk.TryGetUserId(out int userId));
        Assert.Equal(42, userId);
        Assert.False(principalSinId.TryGetUserId(out _));
    }

    [Fact]
    public async Task UsuarioController_Create_RechazaPasswordMenorA8Caracteres()
    {
        var controller = new UsuarioController(
            new UsuarioRepositorio(_context),
            new EmpleadoRepositorio(_context),
            new Microsoft.AspNetCore.Identity.PasswordHasher<Usuario>(),
            new FakeWebHostEnvironment());

        var result = await controller.Create(
            new Usuario { email = "nuevo@taller.com", rol = "Empleado" },
            password_hash: "12345",
            EmpleadoId: null);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey("password_hash"));
    }

    [Fact]
    public async Task OrdenTrabajoController_CambiarEstado_RechazaRetrocesoYPermiteAvanceLineal()
    {
        var (emp, ot, _) = await SeedBasicoAsync();
        var user = new Usuario { email = "mec.estados@taller.com", password_hash = "x", rol = "Empleado" };
        _context.Usuario.Add(user);
        await _context.SaveChangesAsync();
        emp.UsuarioId = user.id;
        await _context.SaveChangesAsync();

        var controller = new OrdenTrabajoController(new OrdenTrabajoRepositorio(_context));
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("Id", user.id.ToString()), new Claim(ClaimTypes.Role, "Empleado")], "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new NoOpTempDataProvider());

        // Intento inválido: EnReparacion -> Pendiente (retroceso)
        var resInvalido = await controller.CambiarEstado(ot.Id, (int)EstadoOrden.Pendiente);
        Assert.IsType<RedirectToActionResult>(resInvalido);
        Assert.NotNull(controller.TempData["Error"]);
        Assert.Equal(EstadoOrden.EnReparacion, (await _context.OrdenTrabajo.FindAsync(ot.Id))!.Estado);

        // Intento válido: EnReparacion -> Finalizada
        var resValido = await controller.CambiarEstado(ot.Id, (int)EstadoOrden.Finalizada);
        Assert.IsType<RedirectToActionResult>(resValido);
        Assert.Equal(EstadoOrden.Finalizada, (await _context.OrdenTrabajo.FindAsync(ot.Id))!.Estado);
    }

    [Fact]
    public async Task RepuestosApiController_GetStock_AplicaPaginadoPorDefecto()
    {
        for (int i = 1; i <= 55; i++)
        {
            _context.Repuesto.Add(new Repuesto
            {
                codigo = $"R-{i:D3}",
                descripcion = $"Repuesto {i}",
                cantidadStock = 5,
                precioUnitario = 100
            });
        }
        await _context.SaveChangesAsync();

        var api = new TallerBecerraAguilera.Controllers.Api.RepuestosApiController(new RepuestoRepositorio(_context));
        var ok = Assert.IsType<OkObjectResult>(await api.GetStock());
        var items = Assert.IsAssignableFrom<System.Collections.IEnumerable>(ok.Value);
        Assert.Equal(50, items.Cast<object>().Count());
    }

    [Fact]
    public async Task OrdenTrabajo_DeleteAsync_HaceBajaLogicaYBloqueaSiTieneHerramientaSinDevolver()
    {
        var (emp, ot, _) = await SeedBasicoAsync();
        var herramienta = new Herramienta { Codigo = "H-BL", Nombre = "Torquímetro", Estado = EstadoHerramienta.EnUso };
        _context.Herramienta.Add(herramienta);
        await _context.SaveChangesAsync();

        var prestamo = new OtHerramienta { ot_id = ot.Id, herramienta_id = herramienta.Id, empleado_id = emp.Id };
        _context.OtHerramienta.Add(prestamo);
        await _context.SaveChangesAsync();

        var repo = new OrdenTrabajoRepositorio(_context);

        // Con herramienta sin devolver debe bloquear
        var (okBloq, _) = await repo.DeleteAsync(ot.Id);
        Assert.False(okBloq);
        Assert.Equal(EstadoOrden.EnReparacion, (await _context.OrdenTrabajo.FindAsync(ot.Id))!.Estado);

        // Tras devolver herramienta, marca Estado = Anulada (baja lógica) sin borrar la fila
        prestamo.fecha_devolucion = DateTime.Now;
        await _context.SaveChangesAsync();

        var (okAnul, _) = await repo.DeleteAsync(ot.Id);
        Assert.True(okAnul);
        var otDb = await _context.OrdenTrabajo.FindAsync(ot.Id);
        Assert.NotNull(otDb);
        Assert.Equal(EstadoOrden.Anulada, otDb!.Estado);
    }

    [Fact]
    public async Task Proveedor_DeleteAsync_BloqueadoPorRestrictSiTienePedidos()
    {
        var (emp, _, _) = await SeedBasicoAsync();
        var prov = new Proveedor { Nombre = "Prov Con Pedidos" };
        _context.Proveedor.Add(prov);
        await _context.SaveChangesAsync();

        _context.PedidoRepuesto.Add(new PedidoRepuesto { ProveedorId = prov.Id, EmpleadoId = emp.Id });
        await _context.SaveChangesAsync();

        var repo = new ProveedorRepositorio(_context);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repo.DeleteAsync(prov.Id));
        Assert.NotNull(await _context.Proveedor.FindAsync(prov.Id));
    }

    [Fact]
    public async Task ImagenHerramienta_EliminarAsync_BorraArchivoFisicoYRegistroBd()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "taller-img-test-" + Guid.NewGuid().ToString("N"));
        var carpeta = Path.Combine(tempRoot, "uploads", "herramienta");
        Directory.CreateDirectory(carpeta);
        var archivoFisico = Path.Combine(carpeta, "prueba.png");
        await File.WriteAllBytesAsync(archivoFisico, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        try
        {
            var herramienta = new Herramienta { Codigo = "H-IMG", Nombre = "Calibre", Estado = EstadoHerramienta.Disponible };
            _context.Herramienta.Add(herramienta);
            await _context.SaveChangesAsync();

            var img = new ImagenHerramienta { HerramientaId = herramienta.Id, Url = "/uploads/herramienta/prueba.png" };
            _context.ImagenHerramienta.Add(img);
            await _context.SaveChangesAsync();

            var repo = new ImagenHerramientaRepositorio(_context, new FakeWebHostEnvironment { WebRootPath = tempRoot });
            await repo.EliminarAsync(img.Id);

            Assert.False(File.Exists(archivoFisico));
            Assert.Null(await _context.ImagenHerramienta.FindAsync(img.Id));
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    [Fact]
    public async Task UsuarioController_EditarAvatar_EliminarRestauraDefaultYBorraArchivoAnterior()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "taller-avatar-test-" + Guid.NewGuid().ToString("N"));
        var carpeta = Path.Combine(tempRoot, "uploads", "avatars");
        Directory.CreateDirectory(carpeta);
        var avatarViejo = Path.Combine(carpeta, "viejo.png");
        var avatarDefault = Path.Combine(carpeta, "default.jpg");
        await File.WriteAllBytesAsync(avatarViejo, [0x89, 0x50, 0x4E, 0x47]);
        await File.WriteAllBytesAsync(avatarDefault, [0xFF, 0xD8, 0xFF, 0xE0]);

        try
        {
            var user = new Usuario { email = "avatar@taller.com", password_hash = "hash", rol = "Empleado", avatar_path = "/uploads/avatars/viejo.png" };
            _context.Usuario.Add(user);
            await _context.SaveChangesAsync();

            var controller = new UsuarioController(
                new UsuarioRepositorio(_context),
                new EmpleadoRepositorio(_context),
                new Microsoft.AspNetCore.Identity.PasswordHasher<Usuario>(),
                new FakeWebHostEnvironment { WebRootPath = tempRoot });

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("Id", user.id.ToString()), new Claim(ClaimTypes.Role, "Empleado")], "Cookies"))
            };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, new NoOpTempDataProvider());

            var result = await controller.EditarAvatar(null, EliminarAvatar: true);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.False(File.Exists(avatarViejo));
            Assert.True(File.Exists(avatarDefault));
            Assert.Equal("/uploads/avatars/default.jpg", (await _context.Usuario.FindAsync(user.id))!.avatar_path);
        }
        finally
        {
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }
    }

    private sealed class FakeWebHostEnvironment : Microsoft.AspNetCore.Hosting.IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider { get; set; } = null!;
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class NoOpTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
