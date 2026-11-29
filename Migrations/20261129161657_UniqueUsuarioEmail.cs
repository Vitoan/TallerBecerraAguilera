using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TallerBecerraAguilera.Migrations
{
    /// <inheritdoc />
    public partial class UniqueUsuarioEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_usuario_email",
                table: "usuario",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_usuario_email",
                table: "usuario");
        }
    }
}
