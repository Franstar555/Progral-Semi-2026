USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;

SELECT
    (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) AS tablas_usuario,
    (SELECT COUNT(*) FROM sys.foreign_keys) AS claves_foraneas;

SELECT
    esquema = SCHEMA_NAME(t.schema_id),
    tabla = t.name,
    filas = SUM(p.rows)
FROM sys.tables AS t
INNER JOIN sys.partitions AS p
    ON p.object_id = t.object_id
   AND p.index_id IN (0, 1)
WHERE t.is_ms_shipped = 0
GROUP BY t.schema_id, t.name
ORDER BY t.name;

SELECT
    indice = i.name,
    tabla = OBJECT_NAME(i.object_id),
    i.is_unique,
    i.has_filter,
    i.filter_definition
FROM sys.indexes AS i
WHERE i.name IN
(
    N'UX_Categorias_Nombre',
    N'UX_Habilidades_Nombre',
    N'UX_Participantes_Actividad_Usuario',
    N'UQ_DEPARTAMENTOS_Nombre',
    N'IX_Solicitudes_Departamento_Prioridad',
    N'IX_Usuarios_FechaRegistro_Rol',
    N'IX_Solicitudes_Fecha_Estado',
    N'IX_Donaciones_Fecha_Estado',
    N'IX_Mascotas_Fecha_Estado',
    N'IX_Ofertas_Fecha_Estado',
    N'IX_Ayudas_Fecha_Estado',
    N'IX_Reportes_Fecha_Estado',
    N'IX_Actividades_Fecha_Estado',
    N'IX_Participantes_Actividad_Estado'
)
ORDER BY OBJECT_NAME(i.object_id), i.name;

SELECT
    N'DEPARTAMENTOS' AS catalogo, COUNT(*) AS departamentos
FROM dbo.DEPARTAMENTOS;

SELECT
    s.id_solicitud, s.id_departamento, d.nombre AS departamento, s.prioridad, s.estado
FROM dbo.SOLICITUDES_AYUDA s
LEFT JOIN dbo.DEPARTAMENTOS d ON d.id_departamento = s.id_departamento
ORDER BY s.id_solicitud;

SELECT
    COUNT(*) AS solicitudes_sin_departamento
FROM dbo.SOLICITUDES_AYUDA
WHERE id_departamento IS NULL;

SELECT
    columna = N'REPORTES_COMUNITARIOS.fecha_resolucion',
    existe = CASE WHEN COL_LENGTH(N'dbo.REPORTES_COMUNITARIOS', N'fecha_resolucion') IS NULL THEN 0 ELSE 1 END;

SELECT nombre, COUNT(*) AS total
FROM dbo.CATEGORIAS
GROUP BY nombre
ORDER BY nombre;

SELECT nombre_habilidad, COUNT(*) AS total
FROM dbo.HABILIDADES
GROUP BY nombre_habilidad
ORDER BY nombre_habilidad;

SELECT id_actividad, id_usuario, COUNT(*) AS inscripciones_por_par
FROM dbo.PARTICIPANTES_ACTIVIDAD
GROUP BY id_actividad, id_usuario
HAVING COUNT(*) > 1;

SELECT
    a.id_ayuda,
    a.id_solicitud,
    a.id_oferta,
    a.estado AS estado_ayuda,
    s.estado AS estado_solicitud,
    o.estado AS estado_oferta,
    N'Ayuda en proceso: solicitud y oferta deberían reflejar En proceso.' AS observacion
FROM dbo.AYUDAS AS a
LEFT JOIN dbo.SOLICITUDES_AYUDA AS s ON s.id_solicitud = a.id_solicitud
LEFT JOIN dbo.OFERTAS_AYUDA AS o ON o.id_oferta = a.id_oferta
WHERE UPPER(LTRIM(RTRIM(ISNULL(a.estado, N'')))) = N'EN PROCESO'
  AND
  (
      UPPER(LTRIM(RTRIM(ISNULL(s.estado, N'')))) <> N'EN PROCESO'
      OR UPPER(LTRIM(RTRIM(ISNULL(o.estado, N'')))) <> N'EN PROCESO'
  );

SELECT
    o.id_oferta,
    o.estado AS estado_oferta,
    COUNT(a.id_ayuda) AS ayudas_en_proceso,
    N'La oferta figura En proceso sin una ayuda activa.' AS observacion
FROM dbo.OFERTAS_AYUDA AS o
LEFT JOIN dbo.AYUDAS AS a
    ON a.id_oferta = o.id_oferta
   AND UPPER(LTRIM(RTRIM(ISNULL(a.estado, N'')))) = N'EN PROCESO'
WHERE UPPER(LTRIM(RTRIM(ISNULL(o.estado, N'')))) = N'EN PROCESO'
GROUP BY o.id_oferta, o.estado
HAVING COUNT(a.id_ayuda) = 0;
GO
