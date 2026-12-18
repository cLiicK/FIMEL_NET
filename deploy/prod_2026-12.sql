-- ===== 20261217044619_PacientesPorInstitucion =====
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217044619_PacientesPorInstitucion'
)
BEGIN
    ALTER TABLE [Pacientes] ADD [IdInstitucion] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217044619_PacientesPorInstitucion'
)
BEGIN

                    UPDATE p SET p.IdInstitucion = u.IdInstitucion
                    FROM Pacientes p
                    INNER JOIN Usuarios u ON u.Id = p.UsuarioCreacion
                    WHERE p.IdInstitucion IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217044619_PacientesPorInstitucion'
)
BEGIN

                    UPDATE p SET p.IdInstitucion = x.IdInstitucion
                    FROM Pacientes p
                    CROSS APPLY (
                        SELECT TOP 1 uc.IdInstitucion
                        FROM Consultas c
                        INNER JOIN Usuarios uc ON uc.Id = c.UsuarioCreacion
                        WHERE c.Id_Paciente = p.Id AND uc.IdInstitucion IS NOT NULL
                        GROUP BY uc.IdInstitucion
                        ORDER BY COUNT(*) DESC, MAX(c.Id) DESC) x
                    WHERE p.IdInstitucion IS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217044619_PacientesPorInstitucion'
)
BEGIN

                    UPDATE Pacientes SET IdInstitucion = 1
                    WHERE IdInstitucion IS NULL
                      AND EXISTS (SELECT 1 FROM Instituciones WHERE Id = 1);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217044619_PacientesPorInstitucion'
)
BEGIN
    CREATE INDEX [IX_Pacientes_IdInstitucion_Rut] ON [Pacientes] ([IdInstitucion], [Rut]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217044619_PacientesPorInstitucion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217044619_PacientesPorInstitucion', N'9.0.5');
END;

COMMIT;
GO


-- ===== 20261217061810_ExamenesArchivoEnAlmacenamiento =====
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217061810_ExamenesArchivoEnAlmacenamiento'
)
BEGIN
    ALTER TABLE [ExamenesPaciente] ADD [RutaArchivo] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217061810_ExamenesArchivoEnAlmacenamiento'
)
BEGIN
    ALTER TABLE [ExamenesPaciente] ADD [TamanoBytes] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217061810_ExamenesArchivoEnAlmacenamiento'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217061810_ExamenesArchivoEnAlmacenamiento', N'9.0.5');
END;

COMMIT;
GO


-- ===== 20261217171345_DataProtectionKeys =====
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171345_DataProtectionKeys'
)
BEGIN
    CREATE TABLE [DataProtectionKeys] (
        [Id] int NOT NULL IDENTITY,
        [FriendlyName] nvarchar(max) NULL,
        [Xml] nvarchar(max) NULL,
        CONSTRAINT [PK_DataProtectionKeys] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171345_DataProtectionKeys'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217171345_DataProtectionKeys', N'9.0.5');
END;

COMMIT;
GO


-- ===== 20261217171640_EncuestasAtencion =====
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN
    ALTER TABLE [ConfiguracionesUsuario] ADD [EncuestaAutomatica] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN
    CREATE TABLE [EncuestasAtencion] (
        [Id] int NOT NULL IDENTITY,
        [Token] nvarchar(64) NOT NULL,
        [IdProfesional] int NOT NULL,
        [IdInstitucion] int NULL,
        [IdPaciente] int NULL,
        [IdConsulta] int NULL,
        [NombrePaciente] nvarchar(200) NULL,
        [CorreoPaciente] nvarchar(200) NULL,
        [Origen] nvarchar(20) NOT NULL,
        [FechaVencimiento] datetime2 NOT NULL,
        [FechaRespuesta] datetime2 NULL,
        [Calificacion] int NULL,
        [Comentario] nvarchar(2000) NULL,
        [Anonimo] bit NOT NULL,
        [Vigente] nvarchar(max) NULL,
        [FechaCreacion] datetime2 NULL,
        CONSTRAINT [PK_EncuestasAtencion] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN
    CREATE INDEX [IX_EncuestasAtencion_IdInstitucion_FechaRespuesta] ON [EncuestasAtencion] ([IdInstitucion], [FechaRespuesta]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN
    CREATE INDEX [IX_EncuestasAtencion_IdProfesional_FechaRespuesta] ON [EncuestasAtencion] ([IdProfesional], [FechaRespuesta]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EncuestasAtencion_Token] ON [EncuestasAtencion] ([Token]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN

    IF NOT EXISTS (SELECT 1 FROM Modulos WHERE Controller = N'Opiniones')
    BEGIN
        INSERT INTO Modulos (Nombre, Controller, Accion, Orden, Vigente, FechaCreacion)
        VALUES (N'Opiniones', N'Opiniones', N'Index', 50, 'S', GETDATE());

        DECLARE @IdModulo INT = SCOPE_IDENTITY();

        INSERT INTO ModuloPerfil (ModuloId, PerfilId, Vigente, FechaCreacion)
        SELECT @IdModulo, p.Id, 'S', GETDATE() FROM Perfiles p WHERE p.Id IN (1, 2);
    END

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217171640_EncuestasAtencion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217171640_EncuestasAtencion', N'9.0.5');
END;

COMMIT;
GO


-- ===== 20261217180353_PerfilesPublicos =====
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    ALTER TABLE [EncuestasAtencion] ADD [Verificada] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    CREATE TABLE [PerfilesPublicos] (
        [Id] int NOT NULL IDENTITY,
        [IdUsuario] int NOT NULL,
        [Slug] nvarchar(80) NOT NULL,
        [NombreMostrar] nvarchar(200) NULL,
        [Profesion] nvarchar(100) NULL,
        [Especialidad] nvarchar(200) NULL,
        [Descripcion] nvarchar(4000) NULL,
        [Formacion] nvarchar(2000) NULL,
        [Temas] nvarchar(1000) NULL,
        [AtiendeA] nvarchar(200) NULL,
        [Presencial] bit NOT NULL,
        [Online] bit NOT NULL,
        [Region] nvarchar(100) NULL,
        [Comuna] nvarchar(100) NULL,
        [Direccion] nvarchar(300) NULL,
        [Telefono] nvarchar(30) NULL,
        [EmailContacto] nvarchar(200) NULL,
        [FormasPago] nvarchar(300) NULL,
        [Prestaciones] nvarchar(max) NULL,
        [Foto] nvarchar(max) NULL,
        [Publicado] bit NOT NULL,
        [TokenConfirmacion] nvarchar(64) NULL,
        [FechaSolicitudPlanCompleto] datetime2 NULL,
        [FechaActualizacion] datetime2 NULL,
        [Vigente] nvarchar(max) NULL,
        [FechaCreacion] datetime2 NULL,
        CONSTRAINT [PK_PerfilesPublicos] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PerfilesPublicos_IdUsuario] ON [PerfilesPublicos] ([IdUsuario]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    CREATE INDEX [IX_PerfilesPublicos_Publicado_Comuna] ON [PerfilesPublicos] ([Publicado], [Comuna]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PerfilesPublicos_Slug] ON [PerfilesPublicos] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    UPDATE EncuestasAtencion SET Verificada = 1 WHERE IdPaciente IS NOT NULL OR IdConsulta IS NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN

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

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217180353_PerfilesPublicos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217180353_PerfilesPublicos', N'9.0.5');
END;

COMMIT;
GO


