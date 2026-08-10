using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace TallerBecerraAguilera.Migrations
{
    /// <inheritdoc />
    public partial class InitialRefactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cliente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Apellido = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Dni = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    Telefono = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    Created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cliente", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "herramienta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Codigo = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Ubicacion = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    Created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_herramienta", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "proveedor",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Contacto = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    Telefono = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    Condiciones_compra = table.Column<string>(type: "longtext", nullable: true),
                    Created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proveedor", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "usuario",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    email = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    password_hash = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    rol = table.Column<string>(type: "longtext", nullable: false),
                    avatar_path = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "vehiculo",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    patente = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    marca = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    modelo = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    anio = table.Column<int>(type: "int", nullable: false),
                    tipo = table.Column<int>(type: "int", nullable: false),
                    observaciones = table.Column<string>(type: "longtext", nullable: true),
                    cliente_id = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehiculo", x => x.id);
                    table.ForeignKey(
                        name: "FK_vehiculo_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "cliente",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ImagenHerramienta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    HerramientaId = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "longtext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImagenHerramienta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImagenHerramienta_herramienta_HerramientaId",
                        column: x => x.HerramientaId,
                        principalTable: "herramienta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "repuesto",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    codigo = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    descripcion = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    precio_unitario = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    cantidad_stock = table.Column<int>(type: "int", nullable: false),
                    stock_minimo = table.Column<int>(type: "int", nullable: false),
                    proveedor_id = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repuesto", x => x.id);
                    table.ForeignKey(
                        name: "FK_repuesto_proveedor_proveedor_id",
                        column: x => x.proveedor_id,
                        principalTable: "proveedor",
                        principalColumn: "Id");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "empleado",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Nombre = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Apellido = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Dni = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    Telefono = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    usuario_id = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_empleado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_empleado_usuario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuario",
                        principalColumn: "id");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ordenes_trabajo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    descripcion_falla = table.Column<string>(type: "longtext", nullable: false),
                    fecha_ingreso = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    fecha_estimada_entrega = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    horas_estimadas = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    vehiculo_id = table.Column<int>(type: "int", nullable: false),
                    empleado_id = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ordenes_trabajo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ordenes_trabajo_empleado_empleado_id",
                        column: x => x.empleado_id,
                        principalTable: "empleado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ordenes_trabajo_vehiculo_vehiculo_id",
                        column: x => x.vehiculo_id,
                        principalTable: "vehiculo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "pedidos_repuestos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    fecha_pedido = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    proveedor_id = table.Column<int>(type: "int", nullable: false),
                    empleado_id = table.Column<int>(type: "int", nullable: false),
                    Created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedidos_repuestos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pedidos_repuestos_empleado_empleado_id",
                        column: x => x.empleado_id,
                        principalTable: "empleado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_pedidos_repuestos_proveedor_proveedor_id",
                        column: x => x.proveedor_id,
                        principalTable: "proveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ot_herramientas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ot_id = table.Column<int>(type: "int", nullable: false),
                    herramienta_id = table.Column<int>(type: "int", nullable: false),
                    empleado_id = table.Column<int>(type: "int", nullable: false),
                    fecha_prestamo = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    fecha_devolucion = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ot_herramientas", x => x.id);
                    table.ForeignKey(
                        name: "FK_ot_herramientas_empleado_empleado_id",
                        column: x => x.empleado_id,
                        principalTable: "empleado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ot_herramientas_herramienta_herramienta_id",
                        column: x => x.herramienta_id,
                        principalTable: "herramienta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ot_herramientas_ordenes_trabajo_ot_id",
                        column: x => x.ot_id,
                        principalTable: "ordenes_trabajo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ot_repuestos",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ot_id = table.Column<int>(type: "int", nullable: false),
                    repuesto_id = table.Column<int>(type: "int", nullable: false),
                    empleado_id = table.Column<int>(type: "int", nullable: false),
                    cantidad_usada = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ot_repuestos", x => x.id);
                    table.ForeignKey(
                        name: "FK_ot_repuestos_empleado_empleado_id",
                        column: x => x.empleado_id,
                        principalTable: "empleado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ot_repuestos_ordenes_trabajo_ot_id",
                        column: x => x.ot_id,
                        principalTable: "ordenes_trabajo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ot_repuestos_repuesto_repuesto_id",
                        column: x => x.repuesto_id,
                        principalTable: "repuesto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "pedido_repuestos",
                columns: table => new
                {
                    pedido_id = table.Column<int>(type: "int", nullable: false),
                    repuesto_id = table.Column<int>(type: "int", nullable: false),
                    cantidad_solicitada = table.Column<int>(type: "int", nullable: false),
                    cantidad_recibida = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedido_repuestos", x => new { x.pedido_id, x.repuesto_id });
                    table.ForeignKey(
                        name: "FK_pedido_repuestos_pedidos_repuestos_pedido_id",
                        column: x => x.pedido_id,
                        principalTable: "pedidos_repuestos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_pedido_repuestos_repuesto_repuesto_id",
                        column: x => x.repuesto_id,
                        principalTable: "repuesto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_cliente_Dni",
                table: "cliente",
                column: "Dni",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cliente_Email",
                table: "cliente",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_empleado_Dni",
                table: "empleado",
                column: "Dni",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_empleado_usuario_id",
                table: "empleado",
                column: "usuario_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_herramienta_Codigo",
                table: "herramienta",
                column: "Codigo");

            migrationBuilder.CreateIndex(
                name: "IX_herramienta_Estado",
                table: "herramienta",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_ImagenHerramienta_HerramientaId",
                table: "ImagenHerramienta",
                column: "HerramientaId");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_empleado_id",
                table: "ordenes_trabajo",
                column: "empleado_id");

            migrationBuilder.CreateIndex(
                name: "IX_ordenes_trabajo_vehiculo_id",
                table: "ordenes_trabajo",
                column: "vehiculo_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_herramientas_empleado_id",
                table: "ot_herramientas",
                column: "empleado_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_herramientas_herramienta_id",
                table: "ot_herramientas",
                column: "herramienta_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_herramientas_ot_id",
                table: "ot_herramientas",
                column: "ot_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_repuestos_empleado_id",
                table: "ot_repuestos",
                column: "empleado_id");

            migrationBuilder.CreateIndex(
                name: "IX_ot_repuestos_ot_id_repuesto_id",
                table: "ot_repuestos",
                columns: new[] { "ot_id", "repuesto_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ot_repuestos_repuesto_id",
                table: "ot_repuestos",
                column: "repuesto_id");

            migrationBuilder.CreateIndex(
                name: "IX_pedido_repuestos_repuesto_id",
                table: "pedido_repuestos",
                column: "repuesto_id");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_repuestos_empleado_id",
                table: "pedidos_repuestos",
                column: "empleado_id");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_repuestos_Estado",
                table: "pedidos_repuestos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_repuestos_proveedor_id",
                table: "pedidos_repuestos",
                column: "proveedor_id");

            migrationBuilder.CreateIndex(
                name: "IX_proveedor_Nombre",
                table: "proveedor",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_repuesto_proveedor_id",
                table: "repuesto",
                column: "proveedor_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehiculo_cliente_id",
                table: "vehiculo",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehiculo_patente",
                table: "vehiculo",
                column: "patente",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImagenHerramienta");

            migrationBuilder.DropTable(
                name: "ot_herramientas");

            migrationBuilder.DropTable(
                name: "ot_repuestos");

            migrationBuilder.DropTable(
                name: "pedido_repuestos");

            migrationBuilder.DropTable(
                name: "herramienta");

            migrationBuilder.DropTable(
                name: "ordenes_trabajo");

            migrationBuilder.DropTable(
                name: "pedidos_repuestos");

            migrationBuilder.DropTable(
                name: "repuesto");

            migrationBuilder.DropTable(
                name: "vehiculo");

            migrationBuilder.DropTable(
                name: "empleado");

            migrationBuilder.DropTable(
                name: "proveedor");

            migrationBuilder.DropTable(
                name: "cliente");

            migrationBuilder.DropTable(
                name: "usuario");
        }
    }
}
