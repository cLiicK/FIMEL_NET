using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fimel.Models.Migrations
{
    /// <inheritdoc />
    public partial class PerfilesPublicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Verificada",
                table: "EncuestasAtencion",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PerfilesPublicos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdUsuario = table.Column<int>(type: "int", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    NombreMostrar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Profesion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Especialidad = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Formacion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Temas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AtiendeA = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Presencial = table.Column<bool>(type: "bit", nullable: false),
                    Online = table.Column<bool>(type: "bit", nullable: false),
                    Region = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Comuna = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EmailContacto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FormasPago = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Prestaciones = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Foto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Publicado = table.Column<bool>(type: "bit", nullable: false),
                    TokenConfirmacion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    FechaSolicitudPlanCompleto = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Vigente = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilesPublicos", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesPublicos_IdUsuario",
                table: "PerfilesPublicos",
                column: "IdUsuario",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesPublicos_Publicado_Comuna",
                table: "PerfilesPublicos",
                columns: new[] { "Publicado", "Comuna" });

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesPublicos_Slug",
                table: "PerfilesPublicos",
                column: "Slug",
                unique: true);

            migrationBuilder.Sql("UPDATE EncuestasAtencion SET Verificada = 1 WHERE IdPaciente IS NOT NULL OR IdConsulta IS NOT NULL;");

            // Perfil "Profesional gratuito" (5) y menús: "Mi perfil" para Administrador, Especialista y Profesional gratuito;
            // "Opiniones" también para el Profesional gratuito. Se ven al volver a iniciar sesión.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM Perfiles WHERE Id = 5)
BEGIN
    SET IDENTITY_INSERT Perfiles ON;
    INSERT INTO Perfiles (Id, Descripcion, Vigente, FechaCreacion) VALUES (5, N'Profesional gratuito', 'S', GETDATE());
    SET IDENTITY_INSERT Perfiles OFF;
END

IF NOT EXISTS (SELECT 1 FROM Modulos WHERE Controller = N'MiPerfil')
BEGIN
    INSERT INTO Modulos (Nombre, Controller, Accion, Orden, Vigente, FechaCreacion)
    VALUES (N'Mi perfil público', N'MiPerfil', N'Index', 49, 'S', GETDATE());

    DECLARE @IdModulo INT = SCOPE_IDENTITY();

    INSERT INTO ModuloPerfil (ModuloId, PerfilId, Vigente, FechaCreacion)
    SELECT @IdModulo, p.Id, 'S', GETDATE() FROM Perfiles p WHERE p.Id IN (1, 2, 5);
END

IF NOT EXISTS (SELECT 1 FROM Modulos WHERE Controller = N'ProfesionalesGratuitos')
BEGIN
    INSERT INTO Modulos (Nombre, Controller, Accion, Orden, Vigente, FechaCreacion)
    VALUES (N'Profesionales gratuitos', N'ProfesionalesGratuitos', N'Index', 98, 'S', GETDATE());

    INSERT INTO ModuloPerfil (ModuloId, PerfilId, Vigente, FechaCreacion)
    VALUES (SCOPE_IDENTITY(), 4, 'S', GETDATE());
END

INSERT INTO ModuloPerfil (ModuloId, PerfilId, Vigente, FechaCreacion)
SELECT m.Id, 5, 'S', GETDATE() FROM Modulos m
WHERE m.Controller = N'Opiniones'
  AND NOT EXISTS (SELECT 1 FROM ModuloPerfil mp WHERE mp.ModuloId = m.Id AND mp.PerfilId = 5);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE mp FROM ModuloPerfil mp INNER JOIN Modulos m ON m.Id = mp.ModuloId WHERE m.Controller IN (N'MiPerfil', N'ProfesionalesGratuitos') OR (m.Controller = N'Opiniones' AND mp.PerfilId = 5);
DELETE FROM Modulos WHERE Controller IN (N'MiPerfil', N'ProfesionalesGratuitos');
");

            migrationBuilder.DropTable(
                name: "PerfilesPublicos");

            migrationBuilder.DropColumn(
                name: "Verificada",
                table: "EncuestasAtencion");
        }
    }
}
