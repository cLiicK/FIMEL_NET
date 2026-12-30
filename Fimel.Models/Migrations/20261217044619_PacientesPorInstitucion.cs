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

            // Fichas sin institución por el creador (usuarios antiguos sin institución o sin creador):
            // quedan en la institución de quien más consultas le hizo, si la hay
            migrationBuilder.Sql(@"
                UPDATE p SET p.IdInstitucion = x.IdInstitucion
                FROM Pacientes p
                CROSS APPLY (
                    SELECT TOP 1 uc.IdInstitucion
                    FROM Consultas c
                    INNER JOIN Usuarios uc ON uc.Id = c.UsuarioCreacion
                    WHERE c.Id_Paciente = p.Id AND uc.IdInstitucion IS NOT NULL
                    GROUP BY uc.IdInstitucion
                    ORDER BY COUNT(*) DESC, MAX(c.Id) DESC) x
                WHERE p.IdInstitucion IS NULL;");

            // El resto son fichas antiguas (usuarios 2 y 3, inactivos y sin institución, o sin creador):
            // son de la consulta de Leslie Neira, institución 1 en producción
            migrationBuilder.Sql(@"
                UPDATE Pacientes SET IdInstitucion = 1
                WHERE IdInstitucion IS NULL
                  AND EXISTS (SELECT 1 FROM Instituciones WHERE Id = 1);");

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
