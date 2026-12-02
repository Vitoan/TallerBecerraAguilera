using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TallerBecerraAguilera.Migrations
{
    /// <inheritdoc />
    public partial class RestrictPedidoProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_pedidos_repuestos_proveedor_proveedor_id",
                table: "pedidos_repuestos");

            migrationBuilder.AddForeignKey(
                name: "FK_pedidos_repuestos_proveedor_proveedor_id",
                table: "pedidos_repuestos",
                column: "proveedor_id",
                principalTable: "proveedor",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_pedidos_repuestos_proveedor_proveedor_id",
                table: "pedidos_repuestos");

            migrationBuilder.AddForeignKey(
                name: "FK_pedidos_repuestos_proveedor_proveedor_id",
                table: "pedidos_repuestos",
                column: "proveedor_id",
                principalTable: "proveedor",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
