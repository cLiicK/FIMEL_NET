using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fimel.Models.Migrations
{
    /// <inheritdoc />
    public partial class PacientesPorInstitucion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdInstitucion",
                table: "Pacientes",
                type: "int",
                nullable: true);

            // Cada ficha existente queda en la institución del usuario que la creó
            migrationBuilder.Sql(@"
                UPDATE p SET p.IdInstitucion = u.IdInstitucion
                FROM Pacientes p
                INNER JOIN Usuarios u ON u.Id = p.UsuarioCreacion
                WHERE p.IdInstitucion IS NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_Pacientes_IdInstitucion_Rut",
                table: "Pacientes",
                columns: new[] { "IdInstitucion", "Rut" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pacientes_IdInstitucion_Rut",
                table: "Pacientes");

            migrationBuilder.DropColumn(
                name: "IdInstitucion",
                table: "Pacientes");
        }
    }
}
