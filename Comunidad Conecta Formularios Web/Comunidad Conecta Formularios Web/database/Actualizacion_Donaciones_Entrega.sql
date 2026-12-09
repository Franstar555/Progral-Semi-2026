/*
    Comunidad Conecta - Seguimiento de beneficiarios y entregas de donaciones
    Actualización incremental, idempotente y no destructiva.

    Agrega a DONACIONES las columnas id_usuario_receptor, fecha_reserva y
    fecha_entrega, la clave foránea hacia USUARIOS y un índice filtrado.
    No inventa beneficiarios ni fechas para registros históricos.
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

IF OBJECT_ID(N'dbo.DONACIONES', N'U') IS NULL OR OBJECT_ID(N'dbo.USUARIOS', N'U') IS NULL
BEGIN
    RAISERROR(N'No existen DONACIONES o USUARIOS. Ejecute primero ComunidadConecta_Schema.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.DONACIONES', N'id_usuario_receptor') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.DONACIONES ADD id_usuario_receptor int NULL;';

    IF COL_LENGTH(N'dbo.DONACIONES', N'fecha_reserva') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.DONACIONES ADD fecha_reserva datetime NULL;';

    IF COL_LENGTH(N'dbo.DONACIONES', N'fecha_entrega') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.DONACIONES ADD fecha_entrega datetime NULL;';

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.foreign_keys
        WHERE parent_object_id = OBJECT_ID(N'dbo.DONACIONES')
          AND name = N'FK_DONACIONES_USUARIO_RECEPTOR'
    )
    BEGIN
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.DONACIONES WITH CHECK
            ADD CONSTRAINT FK_DONACIONES_USUARIO_RECEPTOR
            FOREIGN KEY (id_usuario_receptor)
            REFERENCES dbo.USUARIOS(id_usuario);';
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.DONACIONES')
          AND name = N'IX_Donaciones_Receptor_Estado'
    )
    BEGIN
        EXEC sys.sp_executesql N'
            CREATE NONCLUSTERED INDEX IX_Donaciones_Receptor_Estado
            ON dbo.DONACIONES(id_usuario_receptor, estado)
            WHERE id_usuario_receptor IS NOT NULL;';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @mensaje NVARCHAR(2048) = ERROR_MESSAGE();
    RAISERROR(N'No se aplicó la actualización de donaciones: %s', 16, 1, @mensaje);
    SET NOEXEC ON;
END CATCH;
GO

SELECT
    c.name AS columna,
    TYPE_NAME(c.user_type_id) AS tipo,
    c.is_nullable AS permite_null
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'dbo.DONACIONES')
  AND c.name IN (N'id_usuario_receptor', N'fecha_reserva', N'fecha_entrega')
ORDER BY c.column_id;

SELECT N'Actualización de seguimiento de donaciones aplicada. No se modificaron los registros existentes.' AS resultado;
GO

SET NOEXEC OFF;
GO
