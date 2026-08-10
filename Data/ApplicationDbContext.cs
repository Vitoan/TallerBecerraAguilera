using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Cliente> Cliente { get; set; } = null!;
        public DbSet<Vehiculo> Vehiculo { get; set; } = null!;
        public DbSet<Empleado> Empleado { get; set; } = null!;
        public DbSet<Usuario> Usuario { get; set; } = null!;
        public DbSet<Herramienta> Herramienta { get; set; } = null!;
        public DbSet<Proveedor> Proveedor { get; set; } = null!;
        public DbSet<Repuesto> Repuesto { get; set; } = null!;
        public DbSet<OrdenTrabajo> OrdenTrabajo { get; set; } = null!;
        public DbSet<PedidoRepuesto> PedidoRepuesto { get; set; } = null!;
        public DbSet<DetallePedidoRepuesto> DetallePedidoRepuesto { get; set; } = null!;
        public DbSet<OtRepuesto> OtRepuesto { get; set; } = null!;
        public DbSet<OtHerramienta> OtHerramienta { get; set; } = null!;
        public DbSet<ImagenHerramienta> ImagenHerramienta { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // === MAPEO DE TABLAS (snake_case) ===
            modelBuilder.Entity<Cliente>().ToTable("cliente");
            modelBuilder.Entity<Vehiculo>().ToTable("vehiculo");
            modelBuilder.Entity<Empleado>().ToTable("empleado");
            modelBuilder.Entity<Usuario>().ToTable("usuario");
            modelBuilder.Entity<Herramienta>().ToTable("herramienta");
            modelBuilder.Entity<Proveedor>().ToTable("proveedor");
            modelBuilder.Entity<Repuesto>().ToTable("repuesto");
            modelBuilder.Entity<OrdenTrabajo>().ToTable("ordenes_trabajo");
            modelBuilder.Entity<PedidoRepuesto>().ToTable("pedidos_repuestos");
            modelBuilder.Entity<DetallePedidoRepuesto>().ToTable("pedido_repuestos");
            modelBuilder.Entity<OtRepuesto>().ToTable("ot_repuestos");
            modelBuilder.Entity<OtHerramienta>().ToTable("ot_herramientas");

            // === CLAVES COMPUESTAS (Relaciones Muchos a Muchos) ===
            modelBuilder.Entity<DetallePedidoRepuesto>()
                .HasKey(pr => new { pr.pedido_id, pr.repuesto_id });

            // === ÍNDICES Y UNICIDAD ===
            modelBuilder.Entity<Vehiculo>()
                .HasIndex(v => v.patente)
                .IsUnique();

            // ⚠️ NOTA: He ELIMINADO todas las configuraciones de .HasConversion<string>()
            // y las configuraciones manuales de "HasColumnType".
            // Al no poner nada, EF asume automáticamente que el Enum es un INT,
            // lo cual corregirá tu error de "InvalidCastException".
        }
    }
}
