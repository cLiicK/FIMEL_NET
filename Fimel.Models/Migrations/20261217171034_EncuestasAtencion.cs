using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fimel.Models.Migrations
{
    /// <inheritdoc />
    public partial class EncuestasAtencion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EncuestaAutomatica",
                table: "ConfiguracionesUsuario",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "EncuestasAtencion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Token = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IdProfesional = table.Column<int>(type: "int", nullable: false),
                    IdInstitucion = table.Column<int>(type: "int", nullable: true),
                    IdPaciente = table.Column<int>(type: "int", nullable: true),
                    IdConsulta = table.Column<int>(type: "int", nullable: true),
                    NombrePaciente = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CorreoPaciente = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaVencimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Calificacion = table.Column<int>(type: "int", nullable: true),
                    ExplicacionClara = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Puntualidad = table.Column<bool>(type: "bit", nullable: true),
                    Recomendacion = table.Column<int>(type: "int", nullable: true),
                    Comentario = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Anonimo = table.Column<bool>(type: "bit", nullable: false),
                    Vigente = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EncuestasAtencion", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EncuestasAtencion_IdInstitucion_FechaRespuesta",
                table: "EncuestasAtencion",
                columns: new[] { "IdInstitucion", "FechaRespuesta" });

            migrationBuilder.CreateIndex(
                name: "IX_EncuestasAtencion_IdProfesional_FechaRespuesta",
                table: "EncuestasAtencion",
                columns: new[] { "IdProfesional", "FechaRespuesta" });

            migrationBuilder.CreateIndex(
                name: "IX_EncuestasAtencion_Token",
                table: "EncuestasAtencion",
                column: "Token",
                unique: true);

            // Menú: "Opiniones" para Administrador (1) y Especialista (2). Se aplica al volver a iniciar sesión.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM Modulos WHERE Controller = N'Opiniones')
BEGIN
    INSERT INTO Modulos (Nombre, Controller, Accion, Orden, Vigente, FechaCreacion)
    VALUES (N'Opiniones', N'Opiniones', N'Index', 50, 'S', GETDATE());

    DECLARE @IdModulo INT = SCOPE_IDENTITY();

    INSERT INTO ModuloPerfil (ModuloId, PerfilId, Vigente, FechaCreacion)
    SELECT @IdModulo, p.Id, 'S', GETDATE() FROM Perfiles p WHERE p.Id IN (1, 2);
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE mp FROM ModuloPerfil mp INNER JOIN Modulos m ON m.Id = mp.ModuloId WHERE m.Controller = N'Opiniones';
DELETE FROM Modulos WHERE Controller = N'Opiniones';
");

            migrationBuilder.DropTable(
                name: "EncuestasAtencion");

            migrationBuilder.DropColumn(
                name: "EncuestaAutomatica",
                table: "ConfiguracionesUsuario");
        }
    }
}
