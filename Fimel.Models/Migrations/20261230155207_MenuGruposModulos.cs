using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fimel.Models.Migrations
{
    /// <inheritdoc />
    public partial class MenuGruposModulos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdPadre",
                table: "Modulos",
                type: "int",
                nullable: true);

            // Datos del menú en dos niveles. Todo se ubica por Controller/Accion (los Id cambian entre testing y
            // producción) y es idempotente. Cada sentencia va en EXEC para que SQL Server no compile la columna
            // nueva en el mismo batch en que se crea.

            // 1. Grupos: filas sin Controller/Accion
            migrationBuilder.Sql(@"EXEC(N'
INSERT INTO Modulos (Nombre, Controller, Accion, Orden, Vigente, FechaCreacion, IdPadre)
SELECT v.Nombre, '''', '''', v.Orden, ''S'', GETDATE(), NULL
FROM (VALUES (N''Pacientes'', 10), (N''Presencia online'', 50), (N''Administración'', 90)) v(Nombre, Orden)
WHERE NOT EXISTS (SELECT 1 FROM Modulos m WHERE m.Nombre = v.Nombre AND m.Controller = '''' AND m.Vigente = ''S'')')");

            // 2. Páginas que existían sin entrada en el menú
            migrationBuilder.Sql(@"EXEC(N'
INSERT INTO Modulos (Nombre, Controller, Accion, Orden, Vigente, FechaCreacion, IdPadre)
SELECT v.Nombre, v.C, v.A, 0, ''S'', GETDATE(), NULL
FROM (VALUES (N''Historial de pacientes'', ''Pacientes'', ''HistorialPacientes''),
             (N''Historial de consultas'', ''Consulta'', ''HistorialConsultas''),
             (N''Usuarios'', ''Administracion'', ''Usuarios''),
             (N''Instituciones'', ''Administracion'', ''Instituciones''),
             (N''Módulos'', ''Administracion'', ''Modulos''),
             (N''Tipos de consulta'', ''Administracion'', ''TiposConsulta'')) v(Nombre, C, A)
WHERE NOT EXISTS (SELECT 1 FROM Modulos m WHERE m.Controller = v.C AND m.Accion = v.A AND m.Vigente = ''S'')')");

            // 3. Los módulos nuevos los ven los mismos perfiles que ya veían su página de referencia
            migrationBuilder.Sql(@"EXEC(N'
INSERT INTO ModuloPerfil (ModuloId, PerfilId, Vigente, FechaCreacion)
SELECT DISTINCT n.Id, mp.PerfilId, ''S'', GETDATE()
FROM (VALUES (''Pacientes'', ''HistorialPacientes'', ''Pacientes'', ''FichaPaciente''),
             (''Consulta'', ''HistorialConsultas'', ''Consulta'', ''NuevaConsulta''),
             (''Administracion'', ''Usuarios'', ''Administracion'', ''Index''),
             (''Administracion'', ''Instituciones'', ''Administracion'', ''Index''),
             (''Administracion'', ''Modulos'', ''Administracion'', ''Index''),
             (''Administracion'', ''TiposConsulta'', ''Administracion'', ''Index'')) r(C, A, RC, RA)
JOIN Modulos n ON n.Controller = r.C AND n.Accion = r.A AND n.Vigente = ''S''
JOIN Modulos ref ON ref.Controller = r.RC AND ref.Accion = r.RA AND ref.Vigente = ''S''
JOIN ModuloPerfil mp ON mp.ModuloId = ref.Id AND mp.Vigente = ''S''
WHERE NOT EXISTS (SELECT 1 FROM ModuloPerfil x WHERE x.ModuloId = n.Id AND x.PerfilId = mp.PerfilId AND x.Vigente = ''S'')')");

            // 4. Cada módulo a su grupo, con su orden dentro del grupo
            migrationBuilder.Sql(@"EXEC(N'
UPDATE m SET m.IdPadre = g.Id, m.Orden = v.Orden
FROM Modulos m
JOIN (VALUES (''Pacientes'', ''FichaPaciente'', N''Pacientes'', 0),
             (''Pacientes'', ''HistorialPacientes'', N''Pacientes'', 1),
             (''Consulta'', ''NuevaConsulta'', N''Pacientes'', 2),
             (''Consulta'', ''HistorialConsultas'', N''Pacientes'', 3),
             (''MiPerfil'', ''Index'', N''Presencia online'', 1),
             (''Opiniones'', ''Index'', N''Presencia online'', 2),
             (''Administracion'', ''Usuarios'', N''Administración'', 1),
             (''Administracion'', ''Instituciones'', N''Administración'', 2),
             (''Administracion'', ''Modulos'', N''Administración'', 3),
             (''Administracion'', ''TiposConsulta'', N''Administración'', 4),
             (''ProfesionalesGratuitos'', ''Index'', N''Administración'', 5)) v(C, A, G, Orden)
  ON m.Controller = v.C AND m.Accion = v.A AND m.Vigente = ''S''
JOIN Modulos g ON g.Nombre = v.G AND g.Controller = '''' AND g.Vigente = ''S''')");

            // 5. Horario queda suelto entre Pacientes y Presencia online; el panel de Administración sale del
            //    menú porque sus cuatro accesos ahora están en el grupo (la página sigue existiendo)
            migrationBuilder.Sql(@"EXEC(N'
UPDATE Modulos SET Orden = 20 WHERE Controller = ''Horario'' AND Accion = ''MiHorario'' AND IdPadre IS NULL;
UPDATE Modulos SET Vigente = ''N'' WHERE Controller = ''Administracion'' AND Accion = ''Index'' AND Vigente = ''S''')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Vuelve al menú plano: reactiva el panel de Administración, restaura el orden y retira lo agregado
            migrationBuilder.Sql(@"EXEC(N'
UPDATE Modulos SET Vigente = ''S'' WHERE Controller = ''Administracion'' AND Accion = ''Index'' AND Vigente = ''N'';
UPDATE m SET m.Orden = v.Orden
FROM Modulos m
JOIN (VALUES (''Pacientes'', ''FichaPaciente'', 0), (''Consulta'', ''NuevaConsulta'', 1), (''Horario'', ''MiHorario'', 2),
             (''MiPerfil'', ''Index'', 49), (''Opiniones'', ''Index'', 50), (''ProfesionalesGratuitos'', ''Index'', 98)) v(C, A, Orden)
  ON m.Controller = v.C AND m.Accion = v.A AND m.Vigente = ''S'';
UPDATE mp SET mp.Vigente = ''N''
FROM ModuloPerfil mp JOIN Modulos m ON m.Id = mp.ModuloId
WHERE m.Controller = '''' OR (m.Controller = ''Pacientes'' AND m.Accion = ''HistorialPacientes'')
   OR (m.Controller = ''Consulta'' AND m.Accion = ''HistorialConsultas'')
   OR (m.Controller = ''Administracion'' AND m.Accion IN (''Usuarios'', ''Instituciones'', ''Modulos'', ''TiposConsulta''));
UPDATE Modulos SET Vigente = ''N''
WHERE Controller = '''' OR (Controller = ''Pacientes'' AND Accion = ''HistorialPacientes'')
   OR (Controller = ''Consulta'' AND Accion = ''HistorialConsultas'')
   OR (Controller = ''Administracion'' AND Accion IN (''Usuarios'', ''Instituciones'', ''Modulos'', ''TiposConsulta''))')");

            migrationBuilder.DropColumn(
                name: "IdPadre",
                table: "Modulos");
        }
    }
}
