/*
    Comunidad Conecta - Integridad de dominio y normalización de departamentos
    Actualización incremental, idempotente y no destructiva.

    Ejecutar DESPUÉS de:
      1. Actualizacion_Solicitudes_Departamentos_Prioridad.sql
      2. Actualizacion_ComunidadConecta_Rubrica.sql
      3. Actualizacion_Donaciones_Entrega.sql

    Qué hace:
      Paso 1. Unifica la escritura de los estados que solo difieren en
              mayúsculas, espacios o género (por ejemplo 'En Proceso' ->
              'En proceso', 'Perdido' -> 'Perdida'). No cambia el
              significado de ningún registro.
      Paso 2. Escribe USUARIOS.departamento y UBICACIONES.departamento con
              el nombre oficial del catálogo DEPARTAMENTOS cuando el valor
              coincide sin distinguir mayúsculas ni tildes; las cadenas
              vacías pasan a NULL.
      Paso 3. Si todos los valores pertenecen al catálogo, ajusta la
              columna a varchar(50) y crea la clave foránea hacia
              DEPARTAMENTOS(nombre) (ON UPDATE CASCADE). Si hay valores
              fuera del catálogo, los muestra y omite la clave foránea.
      Paso 4. Corrige los valores predeterminados de AYUDAS.estado y
              MASCOTAS.estado para que coincidan con la aplicación.
      Paso 5. Crea restricciones CHECK de dominio solo cuando los datos
              existentes las cumplen; si no, informa y la omite.

    No elimina tablas, columnas ni registros. Realice un respaldo antes.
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

IF OBJECT_ID(N'dbo.DEPARTAMENTOS', N'U') IS NULL
   OR COL_LENGTH(N'dbo.SOLICITUDES_AYUDA', N'id_departamento') IS NULL
   OR COL_LENGTH(N'dbo.REPORTES_COMUNITARIOS', N'fecha_resolucion') IS NULL
   OR COL_LENGTH(N'dbo.DONACIONES', N'id_usuario_receptor') IS NULL
   OR COL_LENGTH(N'dbo.DONACIONES', N'fecha_reserva') IS NULL
   OR COL_LENGTH(N'dbo.DONACIONES', N'fecha_entrega') IS NULL
BEGIN
    RAISERROR(N'Faltan actualizaciones previas. Ejecute en orden: Actualizacion_Solicitudes_Departamentos_Prioridad.sql, Actualizacion_ComunidadConecta_Rubrica.sql y Actualizacion_Donaciones_Entrega.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'tempdb..#ResultadoIntegridad') IS NOT NULL
    DROP TABLE #ResultadoIntegridad;

CREATE TABLE #ResultadoIntegridad
(
    orden INT IDENTITY(1,1) NOT NULL,
    paso NVARCHAR(20) NOT NULL,
    objeto NVARCHAR(128) NOT NULL,
    resultado NVARCHAR(400) NOT NULL
);
GO

/* ===================== Paso 1. Estados canónicos ===================== */

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @filas INT;

    UPDATE dbo.AYUDAS SET estado = 'En proceso'
    WHERE LTRIM(RTRIM(estado)) = 'En proceso' AND estado COLLATE Latin1_General_100_CS_AS <> 'En proceso';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.AYUDAS SET estado = 'Finalizada'
    WHERE LTRIM(RTRIM(estado)) IN ('Finalizada', 'Finalizado') AND estado COLLATE Latin1_General_100_CS_AS <> 'Finalizada';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.AYUDAS SET estado = 'Cancelada'
    WHERE LTRIM(RTRIM(estado)) IN ('Cancelada', 'Cancelado') AND estado COLLATE Latin1_General_100_CS_AS <> 'Cancelada';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'AYUDAS.estado', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.SOLICITUDES_AYUDA SET estado = 'En proceso'
    WHERE LTRIM(RTRIM(estado)) = 'En proceso' AND estado COLLATE Latin1_General_100_CS_AS <> 'En proceso';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.SOLICITUDES_AYUDA SET estado = 'Pendiente'
    WHERE LTRIM(RTRIM(estado)) = 'Pendiente' AND estado COLLATE Latin1_General_100_CS_AS <> 'Pendiente';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.SOLICITUDES_AYUDA SET estado = 'Activa'
    WHERE LTRIM(RTRIM(estado)) = 'Activa' AND estado COLLATE Latin1_General_100_CS_AS <> 'Activa';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.SOLICITUDES_AYUDA SET estado = 'Resuelta'
    WHERE LTRIM(RTRIM(estado)) IN ('Resuelta', 'Resuelto') AND estado COLLATE Latin1_General_100_CS_AS <> 'Resuelta';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.SOLICITUDES_AYUDA SET prioridad = 'Alta'
    WHERE LTRIM(RTRIM(prioridad)) = 'Alta' AND prioridad COLLATE Latin1_General_100_CS_AS <> 'Alta';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.SOLICITUDES_AYUDA SET prioridad = 'Media'
    WHERE LTRIM(RTRIM(prioridad)) = 'Media' AND prioridad COLLATE Latin1_General_100_CS_AS <> 'Media';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.SOLICITUDES_AYUDA SET prioridad = 'Baja'
    WHERE LTRIM(RTRIM(prioridad)) = 'Baja' AND prioridad COLLATE Latin1_General_100_CS_AS <> 'Baja';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'SOLICITUDES_AYUDA.estado/prioridad', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.OFERTAS_AYUDA SET estado = 'En proceso'
    WHERE LTRIM(RTRIM(estado)) = 'En proceso' AND estado COLLATE Latin1_General_100_CS_AS <> 'En proceso';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.OFERTAS_AYUDA SET estado = 'Disponible'
    WHERE LTRIM(RTRIM(estado)) = 'Disponible' AND estado COLLATE Latin1_General_100_CS_AS <> 'Disponible';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.OFERTAS_AYUDA SET estado = 'Finalizada'
    WHERE LTRIM(RTRIM(estado)) IN ('Finalizada', 'Finalizado') AND estado COLLATE Latin1_General_100_CS_AS <> 'Finalizada';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'OFERTAS_AYUDA.estado', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.DONACIONES SET estado = 'En proceso'
    WHERE LTRIM(RTRIM(estado)) = 'En proceso' AND estado COLLATE Latin1_General_100_CS_AS <> 'En proceso';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.DONACIONES SET estado = 'Disponible'
    WHERE LTRIM(RTRIM(estado)) = 'Disponible' AND estado COLLATE Latin1_General_100_CS_AS <> 'Disponible';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.DONACIONES SET estado = 'Entregada'
    WHERE LTRIM(RTRIM(estado)) IN ('Entregada', 'Entregado') AND estado COLLATE Latin1_General_100_CS_AS <> 'Entregada';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'DONACIONES.estado', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.REPORTES_COMUNITARIOS SET estado = 'Pendiente'
    WHERE LTRIM(RTRIM(estado)) = 'Pendiente' AND estado COLLATE Latin1_General_100_CS_AS <> 'Pendiente';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.REPORTES_COMUNITARIOS SET estado = 'En seguimiento'
    WHERE LTRIM(RTRIM(estado)) = 'En seguimiento' AND estado COLLATE Latin1_General_100_CS_AS <> 'En seguimiento';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.REPORTES_COMUNITARIOS SET estado = 'Resuelto'
    WHERE LTRIM(RTRIM(estado)) IN ('Resuelto', 'Resuelta') AND estado COLLATE Latin1_General_100_CS_AS <> 'Resuelto';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'REPORTES_COMUNITARIOS.estado', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.MASCOTAS SET estado = 'Perdida'
    WHERE LTRIM(RTRIM(estado)) IN ('Perdida', 'Perdido') AND estado COLLATE Latin1_General_100_CS_AS <> 'Perdida';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.MASCOTAS SET estado = 'Encontrada'
    WHERE LTRIM(RTRIM(estado)) IN ('Encontrada', 'Encontrado') AND estado COLLATE Latin1_General_100_CS_AS <> 'Encontrada';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.MASCOTAS SET estado = N'En adopci' + NCHAR(243) + N'n'
    WHERE LTRIM(RTRIM(estado)) COLLATE Latin1_General_100_CI_AI = 'En adopcion'
      AND estado COLLATE Latin1_General_100_CS_AS <> N'En adopci' + NCHAR(243) + N'n';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'MASCOTAS.estado', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.ACTIVIDADES SET estado = 'Programada'
    WHERE LTRIM(RTRIM(estado)) = 'Programada' AND estado COLLATE Latin1_General_100_CS_AS <> 'Programada';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.ACTIVIDADES SET estado = 'En curso'
    WHERE LTRIM(RTRIM(estado)) = 'En curso' AND estado COLLATE Latin1_General_100_CS_AS <> 'En curso';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.ACTIVIDADES SET estado = 'Finalizada'
    WHERE LTRIM(RTRIM(estado)) = 'Finalizada' AND estado COLLATE Latin1_General_100_CS_AS <> 'Finalizada';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.ACTIVIDADES SET estado = 'Cancelada'
    WHERE LTRIM(RTRIM(estado)) = 'Cancelada' AND estado COLLATE Latin1_General_100_CS_AS <> 'Cancelada';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'ACTIVIDADES.estado', CONCAT(@filas, N' fila(s) normalizadas'));

    UPDATE dbo.PARTICIPANTES_ACTIVIDAD SET estado = 'Inscrito'
    WHERE LTRIM(RTRIM(estado)) = 'Inscrito' AND estado COLLATE Latin1_General_100_CS_AS <> 'Inscrito';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.PARTICIPANTES_ACTIVIDAD SET estado = 'Cancelado'
    WHERE LTRIM(RTRIM(estado)) = 'Cancelado' AND estado COLLATE Latin1_General_100_CS_AS <> 'Cancelado';
    SET @filas += @@ROWCOUNT;
    UPDATE dbo.PARTICIPANTES_ACTIVIDAD SET estado = 'Inscrito'
    WHERE estado IS NULL;
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'PARTICIPANTES_ACTIVIDAD.estado', CONCAT(@filas, N' fila(s) normalizadas (NULL se interpreta como Inscrito)'));

    UPDATE dbo.USUARIOS SET rol = 'Administrador'
    WHERE LTRIM(RTRIM(rol)) = 'Administrador' AND rol COLLATE Latin1_General_100_CS_AS <> 'Administrador';
    SET @filas = @@ROWCOUNT;
    UPDATE dbo.USUARIOS SET rol = 'Ciudadano'
    WHERE LTRIM(RTRIM(rol)) = 'Ciudadano' AND rol COLLATE Latin1_General_100_CS_AS <> 'Ciudadano';
    SET @filas += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'1', N'USUARIOS.rol', CONCAT(@filas, N' fila(s) normalizadas'));

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje1 NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'Paso 1 revertido: %s', 16, 1, @mensaje1);
    SET NOEXEC ON;
END CATCH;
GO

/* ===================== Paso 2. Departamentos canónicos ===================== */

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @filas2 INT;

    UPDATE dbo.USUARIOS SET departamento = NULL
    WHERE departamento IS NOT NULL AND LTRIM(RTRIM(departamento)) = '';
    SET @filas2 = @@ROWCOUNT;

    UPDATE u
    SET u.departamento = d.nombre
    FROM dbo.USUARIOS u
    INNER JOIN dbo.DEPARTAMENTOS d
        ON LTRIM(RTRIM(u.departamento)) COLLATE Latin1_General_100_CI_AI = d.nombre COLLATE Latin1_General_100_CI_AI
    WHERE u.departamento COLLATE Latin1_General_100_CS_AS <> d.nombre COLLATE Latin1_General_100_CS_AS;
    SET @filas2 += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'2', N'USUARIOS.departamento', CONCAT(@filas2, N' fila(s) con el nombre oficial del catálogo'));

    UPDATE dbo.UBICACIONES SET departamento = NULL
    WHERE departamento IS NOT NULL AND LTRIM(RTRIM(departamento)) = '';
    SET @filas2 = @@ROWCOUNT;

    UPDATE u
    SET u.departamento = d.nombre
    FROM dbo.UBICACIONES u
    INNER JOIN dbo.DEPARTAMENTOS d
        ON LTRIM(RTRIM(u.departamento)) COLLATE Latin1_General_100_CI_AI = d.nombre COLLATE Latin1_General_100_CI_AI
    WHERE u.departamento COLLATE Latin1_General_100_CS_AS <> d.nombre COLLATE Latin1_General_100_CS_AS;
    SET @filas2 += @@ROWCOUNT;
    INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'2', N'UBICACIONES.departamento', CONCAT(@filas2, N' fila(s) con el nombre oficial del catálogo'));

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje2 NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'Paso 2 revertido: %s', 16, 1, @mensaje2);
    SET NOEXEC ON;
END CATCH;
GO

/* ===================== Paso 3. Claves foráneas hacia DEPARTAMENTOS ===================== */

SELECT N'USUARIOS' AS tabla, u.departamento AS valor_fuera_de_catalogo, COUNT(*) AS registros
FROM dbo.USUARIOS u
WHERE u.departamento IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.DEPARTAMENTOS d WHERE d.nombre COLLATE DATABASE_DEFAULT = u.departamento COLLATE DATABASE_DEFAULT)
GROUP BY u.departamento
UNION ALL
SELECT N'UBICACIONES', u.departamento, COUNT(*)
FROM dbo.UBICACIONES u
WHERE u.departamento IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.DEPARTAMENTOS d WHERE d.nombre COLLATE DATABASE_DEFAULT = u.departamento COLLATE DATABASE_DEFAULT)
GROUP BY u.departamento;
GO

BEGIN TRY
    DECLARE @collation SYSNAME =
    (
        SELECT c.collation_name
        FROM sys.columns c
        WHERE c.object_id = OBJECT_ID(N'dbo.DEPARTAMENTOS') AND c.name = N'nombre'
    );
    DECLARE @sql NVARCHAR(MAX);

    IF OBJECT_ID(N'dbo.FK_USUARIOS_DEPARTAMENTOS', N'F') IS NOT NULL
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'3', N'FK_USUARIOS_DEPARTAMENTOS', N'Ya existía');
    ELSE IF EXISTS
    (
        SELECT 1 FROM dbo.USUARIOS u
        WHERE u.departamento IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM dbo.DEPARTAMENTOS d WHERE d.nombre COLLATE DATABASE_DEFAULT = u.departamento COLLATE DATABASE_DEFAULT)
    )
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'3', N'FK_USUARIOS_DEPARTAMENTOS', N'Omitida: hay departamentos fuera del catálogo (ver resultado anterior). Corríjalos desde el perfil y vuelva a ejecutar.');
    ELSE
    BEGIN
        BEGIN TRANSACTION;
        SET @sql = N'ALTER TABLE dbo.USUARIOS ALTER COLUMN departamento varchar(50) COLLATE ' + @collation + N' NULL;';
        EXEC sys.sp_executesql @sql;
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.USUARIOS WITH CHECK ADD CONSTRAINT FK_USUARIOS_DEPARTAMENTOS
                FOREIGN KEY (departamento) REFERENCES dbo.DEPARTAMENTOS (nombre) ON UPDATE CASCADE;';
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.USUARIOS') AND name = N'IX_Usuarios_Departamento')
            CREATE NONCLUSTERED INDEX IX_Usuarios_Departamento ON dbo.USUARIOS (departamento);
        COMMIT TRANSACTION;
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'3', N'FK_USUARIOS_DEPARTAMENTOS', N'Creada (columna ajustada a varchar(50))');
    END;

    IF OBJECT_ID(N'dbo.FK_UBICACIONES_DEPARTAMENTOS', N'F') IS NOT NULL
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'3', N'FK_UBICACIONES_DEPARTAMENTOS', N'Ya existía');
    ELSE IF EXISTS
    (
        SELECT 1 FROM dbo.UBICACIONES u
        WHERE u.departamento IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM dbo.DEPARTAMENTOS d WHERE d.nombre COLLATE DATABASE_DEFAULT = u.departamento COLLATE DATABASE_DEFAULT)
    )
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'3', N'FK_UBICACIONES_DEPARTAMENTOS', N'Omitida: hay departamentos fuera del catálogo (ver resultado anterior). Corríjalos en Ubicaciones y vuelva a ejecutar.');
    ELSE
    BEGIN
        BEGIN TRANSACTION;
        SET @sql = N'ALTER TABLE dbo.UBICACIONES ALTER COLUMN departamento varchar(50) COLLATE ' + @collation + N' NULL;';
        EXEC sys.sp_executesql @sql;
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.UBICACIONES WITH CHECK ADD CONSTRAINT FK_UBICACIONES_DEPARTAMENTOS
                FOREIGN KEY (departamento) REFERENCES dbo.DEPARTAMENTOS (nombre) ON UPDATE CASCADE;';
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.UBICACIONES') AND name = N'IX_Ubicaciones_Departamento')
            CREATE NONCLUSTERED INDEX IX_Ubicaciones_Departamento ON dbo.UBICACIONES (departamento);
        COMMIT TRANSACTION;
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'3', N'FK_UBICACIONES_DEPARTAMENTOS', N'Creada (columna ajustada a varchar(50))');
    END;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje3 NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'Paso 3 revertido: %s', 16, 1, @mensaje3);
    SET NOEXEC ON;
END CATCH;
GO

/* ===================== Paso 4. Valores predeterminados ===================== */

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @nombreDefault SYSNAME;
    DECLARE @definicion NVARCHAR(MAX);
    DECLARE @sql4 NVARCHAR(400);

    SELECT @nombreDefault = dc.name, @definicion = dc.definition
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.AYUDAS') AND c.name = N'estado';

    IF @definicion IS NULL OR @definicion COLLATE Latin1_General_100_CS_AS <> N'(''En proceso'')'
    BEGIN
        IF @nombreDefault IS NOT NULL
        BEGIN
            SET @sql4 = N'ALTER TABLE dbo.AYUDAS DROP CONSTRAINT ' + QUOTENAME(@nombreDefault) + N';';
            EXEC sys.sp_executesql @sql4;
        END;
        ALTER TABLE dbo.AYUDAS ADD CONSTRAINT DF_AYUDAS_Estado DEFAULT ('En proceso') FOR estado;
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'4', N'AYUDAS.estado (default)', N'Actualizado a ''En proceso''');
    END
    ELSE
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'4', N'AYUDAS.estado (default)', N'Sin cambios');

    SET @nombreDefault = NULL;
    SET @definicion = NULL;

    SELECT @nombreDefault = dc.name, @definicion = dc.definition
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.MASCOTAS') AND c.name = N'estado';

    IF @definicion IS NULL OR @definicion COLLATE Latin1_General_100_CS_AS <> N'(''Perdida'')'
    BEGIN
        IF @nombreDefault IS NOT NULL
        BEGIN
            SET @sql4 = N'ALTER TABLE dbo.MASCOTAS DROP CONSTRAINT ' + QUOTENAME(@nombreDefault) + N';';
            EXEC sys.sp_executesql @sql4;
        END;
        ALTER TABLE dbo.MASCOTAS ADD CONSTRAINT DF_MASCOTAS_Estado DEFAULT ('Perdida') FOR estado;
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'4', N'MASCOTAS.estado (default)', N'Actualizado a ''Perdida''');
    END
    ELSE
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'4', N'MASCOTAS.estado (default)', N'Sin cambios');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje4 NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'Paso 4 revertido: %s', 16, 1, @mensaje4);
    SET NOEXEC ON;
END CATCH;
GO

/* ===================== Paso 5. Restricciones CHECK de dominio ===================== */

IF OBJECT_ID(N'tempdb..#Restricciones') IS NOT NULL
    DROP TABLE #Restricciones;

CREATE TABLE #Restricciones
(
    orden INT IDENTITY(1,1) NOT NULL,
    tabla SYSNAME NOT NULL,
    nombre SYSNAME NOT NULL,
    expresion NVARCHAR(400) NOT NULL
);

INSERT INTO #Restricciones (tabla, nombre, expresion) VALUES
(N'USUARIOS', N'CK_USUARIOS_Rol', N'[rol] IN (''Administrador'', ''Ciudadano'')'),
(N'UBICACIONES', N'CK_UBICACIONES_Latitud', N'[latitud] IS NULL OR [latitud] BETWEEN -90 AND 90'),
(N'UBICACIONES', N'CK_UBICACIONES_Longitud', N'[longitud] IS NULL OR [longitud] BETWEEN -180 AND 180'),
(N'SOLICITUDES_AYUDA', N'CK_SOLICITUDES_AYUDA_Prioridad', N'[prioridad] IN (''Alta'', ''Media'', ''Baja'')'),
(N'SOLICITUDES_AYUDA', N'CK_SOLICITUDES_AYUDA_Estado', N'[estado] IN (''Pendiente'', ''Activa'', ''En proceso'', ''Resuelta'', ''Cancelada'')'),
(N'OFERTAS_AYUDA', N'CK_OFERTAS_AYUDA_Estado', N'[estado] IN (''Disponible'', ''En proceso'', ''Finalizada'')'),
(N'AYUDAS', N'CK_AYUDAS_Estado', N'[estado] IN (''En proceso'', ''Finalizada'', ''Cancelada'')'),
(N'DONACIONES', N'CK_DONACIONES_Estado', N'[estado] IN (''Disponible'', ''En proceso'', ''Entregada'')'),
(N'DONACIONES', N'CK_DONACIONES_DonanteDistinto', N'[id_usuario_receptor] IS NULL OR [id_usuario] IS NULL OR [id_usuario_receptor] <> [id_usuario]'),
(N'DONACIONES', N'CK_DONACIONES_FechasSeguimiento', N'[fecha_entrega] IS NULL OR [fecha_reserva] IS NULL OR [fecha_entrega] >= [fecha_reserva]'),
(N'MASCOTAS', N'CK_MASCOTAS_Estado', N'[estado] IN (N''Perdida'', N''Encontrada'', N''En adopci'' + NCHAR(243) + N''n'')'),
(N'REPORTES_COMUNITARIOS', N'CK_REPORTES_COMUNITARIOS_Estado', N'[estado] IN (''Pendiente'', ''En seguimiento'', ''Resuelto'')'),
(N'REPORTES_COMUNITARIOS', N'CK_REPORTES_COMUNITARIOS_Resolucion', N'[fecha_resolucion] IS NULL OR [estado] = ''Resuelto'''),
(N'ACTIVIDADES', N'CK_ACTIVIDADES_Cupos', N'[cupos] > 0'),
(N'ACTIVIDADES', N'CK_ACTIVIDADES_Estado', N'[estado] IN (''Programada'', ''En curso'', ''Finalizada'', ''Cancelada'')'),
(N'PARTICIPANTES_ACTIVIDAD', N'CK_PARTICIPANTES_ACTIVIDAD_Estado', N'[estado] IN (N''Inscrito'', N''Asisti'' + NCHAR(243), N''Cancelado'')');
GO

DECLARE @orden INT = 1;
DECLARE @total INT = (SELECT COUNT(*) FROM #Restricciones);
DECLARE @tabla SYSNAME;
DECLARE @nombre SYSNAME;
DECLARE @expresion NVARCHAR(400);
DECLARE @consulta NVARCHAR(MAX);
DECLARE @infracciones INT;

WHILE @orden <= @total
BEGIN
    SELECT @tabla = tabla, @nombre = nombre, @expresion = expresion
    FROM #Restricciones
    WHERE orden = @orden;

    IF OBJECT_ID(N'dbo.' + QUOTENAME(@nombre), N'C') IS NOT NULL
    BEGIN
        INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'5', @nombre, N'Ya existía');
    END
    ELSE
    BEGIN
        SET @consulta = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@tabla) + N' WHERE NOT (' + @expresion + N');';
        EXEC sys.sp_executesql @consulta, N'@n INT OUTPUT', @n = @infracciones OUTPUT;

        IF @infracciones > 0
        BEGIN
            INSERT INTO #ResultadoIntegridad (paso, objeto, resultado)
            VALUES (N'5', @nombre, CONCAT(N'Omitida: ', @infracciones, N' registro(s) no cumplen la regla. Revise Verificacion_ComunidadConecta_Integridad.sql.'));
        END
        ELSE
        BEGIN
            BEGIN TRY
                SET @consulta = N'ALTER TABLE dbo.' + QUOTENAME(@tabla) + N' WITH CHECK ADD CONSTRAINT ' + QUOTENAME(@nombre) + N' CHECK (' + @expresion + N');';
                EXEC sys.sp_executesql @consulta;
                INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'5', @nombre, N'Creada');
            END TRY
            BEGIN CATCH
                INSERT INTO #ResultadoIntegridad (paso, objeto, resultado) VALUES (N'5', @nombre, LEFT(CONCAT(N'Error: ', ERROR_MESSAGE()), 400));
            END CATCH;
        END;
    END;

    SET @orden += 1;
END;
GO

SELECT paso, objeto, resultado
FROM #ResultadoIntegridad
ORDER BY orden;

SELECT N'Actualización de integridad terminada. Ejecute Verificacion_ComunidadConecta_Integridad.sql para revisar el resultado.' AS resultado;
GO

SET NOEXEC OFF;
GO
