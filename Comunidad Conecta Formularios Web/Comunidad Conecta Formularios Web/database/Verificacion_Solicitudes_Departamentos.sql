/*
    Comunidad Conecta - Verificación de departamentos en solicitudes (solo lectura)
*/

USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;

SELECT DB_NAME() AS base_actual;

SELECT id_departamento, nombre
FROM dbo.DEPARTAMENTOS
ORDER BY nombre;

SELECT
    s.id_solicitud,
    s.titulo,
    d.nombre AS departamento,
    s.prioridad,
    s.estado
FROM dbo.SOLICITUDES_AYUDA s
LEFT JOIN dbo.DEPARTAMENTOS d ON d.id_departamento = s.id_departamento
ORDER BY s.id_solicitud DESC;

SELECT
    COUNT(*) AS solicitudes_sin_departamento
FROM dbo.SOLICITUDES_AYUDA
WHERE id_departamento IS NULL;

SELECT
    fk.name AS clave_foranea,
    OBJECT_NAME(fk.parent_object_id) AS tabla_origen,
    OBJECT_NAME(fk.referenced_object_id) AS tabla_destino
FROM sys.foreign_keys fk
WHERE fk.name = N'FK_Solicitudes_Departamentos';
