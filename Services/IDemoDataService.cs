namespace TallerBecerraAguilera.Services
{
    /// <summary>Resumen de registros por tabla tras consultar, sembrar o resetear datos de demo.</summary>
    public sealed record DemoSummary(
        int Usuarios,
        int Empleados,
        int Clientes,
        int Vehiculos,
        int Proveedores,
        int Repuestos,
        int Herramientas,
        int ImagenesHerramienta,
        int OrdenesTrabajo,
        int OtRepuestos,
        int OtHerramientas,
        int PedidosRepuesto,
        int DetallesPedidoRepuesto,
        DateTimeOffset ExecutedAt,
        string? ExecutedBy);

    public interface IDemoDataService
    {
        bool IsDemoModeEnabled { get; }
        Task<DemoSummary> GetCurrentSummaryAsync(CancellationToken ct = default);
        Task<DemoSummary> SeedAsync(string? executedBy = null, CancellationToken ct = default);
        Task<DemoSummary> ResetAsync(string? executedBy = null, CancellationToken ct = default);
    }
}
