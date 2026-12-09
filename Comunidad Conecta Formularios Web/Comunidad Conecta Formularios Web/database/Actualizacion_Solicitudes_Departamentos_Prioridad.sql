/*
    Comunidad Conecta - Departamento y prioridad en solicitudes
    Actualización incremental, idempotente y no destructiva para bases
    creadas antes de incorporar el catálogo DEPARTAMENTOS.

    Orden de ejecución en una base existente (ver README_DATABASE.md):
      1. Actualizacion_Solicitudes_Departamentos_Prioridad.sql  (este)
      2. Actualizacion_ComunidadConecta_Rubrica.sql
      3. Actualizacion_Donaciones_Entrega.sql
      4. Actualizacion_ComunidadConecta_Integridad.sql

    Realice un respaldo antes de ejecutarlo.
    Las instrucciones que dependen de la columna id_departamento se
    ejecutan con SQL dinámico para que el lote compile aunque la columna
    todavía no exista.
*/

USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.SOLICITUDES_AYUDA', N'U') IS NULL
BEGIN
    RAISERROR(N'No existe dbo.SOLICITUDES_AYUDA. Ejecute primero ComunidadConecta_Schema.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.DEPARTAMENTOS', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.DEPARTAMENTOS
        (
            id_departamento INT IDENTITY(1,1) NOT NULL
                CONSTRAINT PK_DEPARTAMENTOS PRIMARY KEY,
            nombre VARCHAR(50) NOT NULL,
            CONSTRAINT UQ_DEPARTAMENTOS_Nombre UNIQUE (nombre)
        );
    END;

    INSERT INTO dbo.DEPARTAMENTOS (nombre)
    SELECT v.nombre
    FROM (VALUES
        ('Ahuachapán'), ('Cabañas'), ('Chalatenango'), ('Cuscatlán'),
        ('La Libertad'), ('La Paz'), ('La Unión'), ('Morazán'),
        ('San Miguel'), ('San Salvador'), ('San Vicente'), ('Santa Ana'),
        ('Sonsonate'), ('Usulután')
    ) AS v(nombre)
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.DEPARTAMENTOS d
        WHERE LTRIM(RTRIM(d.nombre)) COLLATE Latin1_General_100_CI_AI
            = LTRIM(RTRIM(v.nombre)) COLLATE Latin1_General_100_CI_AI
    );

    IF COL_LENGTH(N'dbo.SOLICITUDES_AYUDA', N'id_departamento') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.SOLICITUDES_AYUDA ADD id_departamento INT NULL;';

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.foreign_keys
        WHERE parent_object_id = OBJECT_ID(N'dbo.SOLICITUDES_AYUDA')
          AND name = N'FK_Solicitudes_Departamentos'
    )
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.SOLICITUDES_AYUDA WITH CHECK
            ADD CONSTRAINT FK_Solicitudes_Departamentos
                FOREIGN KEY (id_departamento)
                REFERENCES dbo.DEPARTAMENTOS(id_departamento);';
    END;

    IF OBJECT_ID(N'dbo.UBICACIONES', N'U') IS NOT NULL
    BEGIN
        EXEC sys.sp_executesql N'
            UPDATE s
            SET s.id_departamento = d.id_departamento
            FROM dbo.SOLICITUDES_AYUDA s
            INNER JOIN dbo.UBICACIONES u ON u.id_ubicacion = s.id_ubicacion
            INNER JOIN dbo.DEPARTAMENTOS d
                ON LTRIM(RTRIM(d.nombre)) COLLATE Latin1_General_100_CI_AI
                 = LTRIM(RTRIM(u.departamento)) COLLATE Latin1_General_100_CI_AI
            WHERE s.id_departamento IS NULL
              AND NULLIF(LTRIM(RTRIM(u.departamento)), '''') IS NOT NULL;';
    END;

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.SOLICITUDES_AYUDA')
          AND name = N'IX_Solicitudes_Departamento_Prioridad'
    )
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE NONCLUSTERED INDEX IX_Solicitudes_Departamento_Prioridad
            ON dbo.SOLICITUDES_AYUDA (id_departamento, prioridad)
            INCLUDE (estado, fecha_publicacion, id_categoria);';
    END;

    DECLARE @constraintEstado SYSNAME;

    SELECT @constraintEstado = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON c.object_id = dc.parent_object_id
       AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.SOLICITUDES_AYUDA')
      AND c.name = N'estado';

    IF @constraintEstado IS NULL OR @constraintEstado <> N'DF_Solicitudes_Estado'
    BEGIN
        IF @constraintEstado IS NOT NULL
        BEGIN
            DECLARE @sql NVARCHAR(400) =
                N'ALTER TABLE dbo.SOLICITUDES_AYUDA DROP CONSTRAINT ' + QUOTENAME(@constraintEstado) + N';';
            EXEC sys.sp_executesql @sql;
        END;

        ALTER TABLE dbo.SOLICITUDES_AYUDA
            ADD CONSTRAINT DF_Solicitudes_Estado DEFAULT ('Pendiente') FOR estado;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'No se aplicó la actualización de departamentos: %s', 16, 1, @mensaje);
    SET NOEXEC ON;
END CATCH;
GO

SELECT N'Actualización de departamentos completada' AS resultado;
SELECT COUNT(*) AS total_departamentos FROM dbo.DEPARTAMENTOS;
EXEC sys.sp_executesql N'
    SELECT COUNT(*) AS solicitudes_con_departamento
    FROM dbo.SOLICITUDES_AYUDA
    WHERE id_departamento IS NOT NULL;';
GO

SET NOEXEC OFF;
GO
