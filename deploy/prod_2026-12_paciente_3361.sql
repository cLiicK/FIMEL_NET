-- Pase a producción dic 2026: correr DESPUÉS de prod_2026-12.sql (necesita Pacientes.IdInstitucion).
-- El paciente 3361 fue creado por el usuario 10 (institución 5), pero su única consulta (5027) la hizo
-- el usuario 9 (institución 4). Con pacientes por institución, la consulta debe colgar de una ficha de la
-- institución 4: se crea esa ficha copiando los datos de la 3361 y se mueve la consulta. La ficha 3361
-- queda en la institución 5, sin consultas. No tiene exámenes, informes, recordatorios, documentos ni
-- consentimientos (verificado en prod el 2026-12-18).
-- Idempotente: si la consulta 5027 ya cuelga de una ficha de la institución 4, no hace nada.
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM Consultas c JOIN Pacientes p ON p.Id = c.Id_Paciente
           WHERE c.Id = 5027 AND p.IdInstitucion = 4)
BEGIN
    PRINT 'Nada que hacer: la consulta 5027 ya está en una ficha de la institución 4.';
END
ELSE IF NOT EXISTS (SELECT 1 FROM Consultas WHERE Id = 5027 AND Id_Paciente = 3361)
BEGIN
    RAISERROR('La consulta 5027 ya no cuelga del paciente 3361: revisar a mano antes de seguir.', 16, 1);
END
ELSE
BEGIN
    DECLARE @NuevoId INT;

    -- Si ya existe una ficha del mismo RUT en la institución 4, se usa esa
    SELECT TOP 1 @NuevoId = p4.Id
    FROM Pacientes p4 JOIN Pacientes p ON p.Id = 3361
    WHERE p4.IdInstitucion = 4 AND p4.Rut = p.Rut AND p.Rut IS NOT NULL;

    IF @NuevoId IS NULL
    BEGIN
        INSERT INTO Pacientes (Rut, Dv, Nombres, PrimerApellido, SegundoApellido, SexoBiologico, FechaNacimiento,
            Direccion, Celular, Email, Nacionalidad, Prevision, AntFamiliares, AntPersonales, AntQuirurgicos,
            Tabaco, DescTabaco, Alcohol, DescAlcohol, Drogas, DescDrogas, Alergias, DescAlergias, Vigente,
            FechaCreacion, Gesta, Parto, Aborto, Menarquia, Menopausia, Religion, RegimenAlimenticio, Medicamentos,
            UsuarioCreacion, IdentidadGenero, OrientacionSexual, TipoDocumento, NumeroDocumento, GrupoRH,
            Inmunizaciones, Talla, IdInstitucion)
        SELECT Rut, Dv, Nombres, PrimerApellido, SegundoApellido, SexoBiologico, FechaNacimiento,
            Direccion, Celular, Email, Nacionalidad, Prevision, AntFamiliares, AntPersonales, AntQuirurgicos,
            Tabaco, DescTabaco, Alcohol, DescAlcohol, Drogas, DescDrogas, Alergias, DescAlergias, Vigente,
            FechaCreacion, Gesta, Parto, Aborto, Menarquia, Menopausia, Religion, RegimenAlimenticio, Medicamentos,
            9, IdentidadGenero, OrientacionSexual, TipoDocumento, NumeroDocumento, GrupoRH,
            Inmunizaciones, Talla, 4
        FROM Pacientes WHERE Id = 3361;

        SET @NuevoId = SCOPE_IDENTITY();
    END

    UPDATE Consultas SET Id_Paciente = @NuevoId WHERE Id = 5027 AND Id_Paciente = 3361;
    PRINT CONCAT('Consulta 5027 movida a la ficha ', @NuevoId, ' (institución 4).');
END

COMMIT;
