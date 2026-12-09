/*
    Comunidad Conecta - Fecha de resolución, unicidad e índices analíticos
    Actualización incremental, idempotente y no destructiva.

    - Agrega REPORTES_COMUNITARIOS.fecha_resolucion si no existe.
    - Crea índices únicos en CATEGORIAS.nombre, HABILIDADES.nombre_habilidad
      y PARTICIPANTES_ACTIVIDAD(id_actividad, id_usuario).
    - Crea los índices usados por el Centro de reportes.

    Si existen duplicados, el script los muestra y se detiene sin borrar
    registros: los lotes siguientes no se ejecutan (SET NOEXEC ON).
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

IF OBJECT_ID(N'dbo.REPORTES_COMUNITARIOS', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PARTICIPANTES_ACTIVIDAD', N'U') IS NULL
   OR OBJECT_ID(N'dbo.CATEGORIAS', N'U') IS NULL
   OR OBJECT_ID(N'dbo.HABILIDADES', N'U') IS NULL
BEGIN
    RAISERROR(N'Faltan tablas del esquema base. Ejecute primero ComunidadConecta_Schema.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @hayDuplicados BIT = 0;

IF EXISTS (SELECT nombre FROM dbo.CATEGORIAS GROUP BY nombre HAVING COUNT(*) > 1)
BEGIN
    SELECT N'CATEGORIAS' AS tabla, nombre, COUNT(*) AS registros_duplicados
    FROM dbo.CATEGORIAS
    GROUP BY nombre
    HAVING COUNT(*) > 1;
    SET @hayDuplicados = 1;
END;

IF EXISTS (SELECT nombre_habilidad FROM dbo.HABILIDADES GROUP BY nombre_habilidad HAVING COUNT(*) > 1)
BEGIN
    SELECT N'HABILIDADES' AS tabla, nombre_habilidad, COUNT(*) AS registros_duplicados
    FROM dbo.HABILIDADES
    GROUP BY nombre_habilidad
    HAVING COUNT(*) > 1;
    SET @hayDuplicados = 1;
END;

IF EXISTS
(
    SELECT 1
    FROM dbo.PARTICIPANTES_ACTIVIDAD
    WHERE id_actividad IS NOT NULL AND id_usuario IS NOT NULL
    GROUP BY id_actividad, id_usuario
    HAVING COUNT(*) > 1
)
BEGIN
    SELECT N'PARTICIPANTES_ACTIVIDAD' AS tabla, id_actividad, id_usuario, COUNT(*) AS registros_duplicados
    FROM dbo.PARTICIPANTES_ACTIVIDAD
    WHERE id_actividad IS NOT NULL AND id_usuario IS NOT NULL
    GROUP BY id_actividad, id_usuario
    HAVING COUNT(*) > 1;
    SET @hayDuplicados = 1;
END;

IF @hayDuplicados = 1
BEGIN
    RAISERROR(N'Hay registros duplicados (ver resultados). Depúrelos manualmente y vuelva a ejecutar el script. No se realizó ningún cambio.', 16, 1);
    SET NOEXEC ON;
END
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.REPORTES_COMUNITARIOS', N'fecha_resolucion') IS NULL
        ALTER TABLE dbo.REPORTES_COMUNITARIOS ADD fecha_resolucion datetime NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PARTICIPANTES_ACTIVIDAD') AND name = N'UX_Participantes_Actividad_Usuario')
        CREATE UNIQUE NONCLUSTERED INDEX UX_Participantes_Actividad_Usuario
            ON dbo.PARTICIPANTES_ACTIVIDAD(id_actividad, id_usuario)
            WHERE id_actividad IS NOT NULL AND id_usuario IS NOT NULL;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CATEGORIAS') AND name = N'UX_Categorias_Nombre')
        CREATE UNIQUE NONCLUSTERED INDEX UX_Categorias_Nombre ON dbo.CATEGORIAS(nombre);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.HABILIDADES') AND name = N'UX_Habilidades_Nombre')
        CREATE UNIQUE NONCLUSTERED INDEX UX_Habilidades_Nombre ON dbo.HABILIDADES(nombre_habilidad);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.USUARIOS') AND name = N'IX_Usuarios_FechaRegistro_Rol')
        CREATE NONCLUSTERED INDEX IX_Usuarios_FechaRegistro_Rol ON dbo.USUARIOS(fecha_registro, rol);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.SOLICITUDES_AYUDA') AND name = N'IX_Solicitudes_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Solicitudes_Fecha_Estado ON dbo.SOLICITUDES_AYUDA(fecha_publicacion, estado) INCLUDE (id_categoria, id_ubicacion, prioridad);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DONACIONES') AND name = N'IX_Donaciones_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Donaciones_Fecha_Estado ON dbo.DONACIONES(fecha_publicacion, estado) INCLUDE (id_categoria, id_ubicacion);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.MASCOTAS') AND name = N'IX_Mascotas_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Mascotas_Fecha_Estado ON dbo.MASCOTAS(fecha_reporte, estado) INCLUDE (id_ubicacion, id_usuario);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.OFERTAS_AYUDA') AND name = N'IX_Ofertas_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Ofertas_Fecha_Estado ON dbo.OFERTAS_AYUDA(fecha_publicacion, estado) INCLUDE (id_categoria, id_ubicacion, id_usuario);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AYUDAS') AND name = N'IX_Ayudas_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Ayudas_Fecha_Estado ON dbo.AYUDAS(fecha, estado) INCLUDE (id_solicitud, id_oferta);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.REPORTES_COMUNITARIOS') AND name = N'IX_Reportes_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Reportes_Fecha_Estado ON dbo.REPORTES_COMUNITARIOS(fecha, estado) INCLUDE (id_categoria, id_ubicacion, id_usuario);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ACTIVIDADES') AND name = N'IX_Actividades_Fecha_Estado')
        CREATE NONCLUSTERED INDEX IX_Actividades_Fecha_Estado ON dbo.ACTIVIDADES(fecha, estado) INCLUDE (cupos, id_ubicacion);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PARTICIPANTES_ACTIVIDAD') AND name = N'IX_Participantes_Actividad_Estado')
        CREATE NONCLUSTERED INDEX IX_Participantes_Actividad_Estado ON dbo.PARTICIPANTES_ACTIVIDAD(id_actividad, estado) INCLUDE (id_usuario);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'No se aplicó la actualización de rúbrica: %s', 16, 1, @mensaje);
    SET NOEXEC ON;
END CATCH;
GO

SELECT N'Actualización de rúbrica aplicada correctamente' AS resultado;
SELECT N'fecha_resolucion' AS columna_verificada,
       CASE WHEN COL_LENGTH(N'dbo.REPORTES_COMUNITARIOS', N'fecha_resolucion') IS NULL THEN 0 ELSE 1 END AS existe;
GO

SET NOEXEC OFF;
GO
