using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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
}
