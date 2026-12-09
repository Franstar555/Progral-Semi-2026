/*
    Comunidad Conecta - Verificación de integridad (solo lectura)

    Ejecutar después de Actualizacion_ComunidadConecta_Integridad.sql o en
    una base creada con ComunidadConecta_Schema.sql. No modifica datos.

    Cada consulta de diagnóstico debería devolver 0 filas, salvo los
    resúmenes y catálogos. Cualquier fila indica un registro que conviene
    revisar manualmente.
*/

USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;
GO

/* 1. Resumen de estructura */
SELECT
    (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) AS tablas_usuario,
    (SELECT COUNT(*) FROM sys.foreign_keys) AS claves_foraneas,
    (SELECT COUNT(*) FROM sys.check_constraints) AS restricciones_check,
    (SELECT COUNT(*) FROM sys.key_constraints WHERE type = 'UQ') AS restricciones_unique,
    (SELECT COUNT(*) FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id
        WHERE t.is_ms_shipped = 0 AND i.is_unique = 1 AND i.is_primary_key = 0 AND i.is_unique_constraint = 0) AS indices_unicos,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE is_not_trusted = 1 OR is_disabled = 1)
      + (SELECT COUNT(*) FROM sys.check_constraints WHERE is_not_trusted = 1 OR is_disabled = 1) AS restricciones_no_confiables;
GO

/* 2. Claves foráneas */
SELECT
    fk.name AS clave_foranea,
    OBJECT_NAME(fkc.parent_object_id) AS tabla_origen,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS columna_origen,
    OBJECT_NAME(fkc.referenced_object_id) AS tabla_destino,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS columna_destino,
    fk.update_referential_action_desc AS al_actualizar,
    fk.delete_referential_action_desc AS al_eliminar,
    fk.is_not_trusted AS no_confiable
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
ORDER BY tabla_origen, columna_origen;
GO

/* 3. Restricciones CHECK */
SELECT
    OBJECT_NAME(cc.parent_object_id) AS tabla,
    cc.name AS restriccion,
    cc.definition AS definicion,
    cc.is_not_trusted AS no_confiable,
    cc.is_disabled AS deshabilitada
FROM sys.check_constraints cc
ORDER BY tabla, restriccion;
GO

/* 4. Valores predeterminados de columnas de estado */
SELECT
    OBJECT_NAME(dc.parent_object_id) AS tabla,
    c.name AS columna,
    dc.name AS restriccion,
    dc.definition AS valor_predeterminado
FROM sys.default_constraints dc
INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
WHERE c.name IN (N'estado', N'rol', N'prioridad')
ORDER BY tabla, columna;
GO

/* 5. Valores fuera del dominio esperado (deberían ser 0 filas) */
SELECT N'USUARIOS.rol' AS columna, rol AS valor, COUNT(*) AS registros
FROM dbo.USUARIOS WHERE rol IS NULL OR rol COLLATE Latin1_General_100_CS_AS NOT IN ('Administrador', 'Ciudadano') GROUP BY rol
UNION ALL
SELECT N'SOLICITUDES_AYUDA.estado', estado, COUNT(*)
FROM dbo.SOLICITUDES_AYUDA WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN ('Pendiente', 'Activa', 'En proceso', 'Resuelta', 'Cancelada') GROUP BY estado
UNION ALL
SELECT N'SOLICITUDES_AYUDA.prioridad', prioridad, COUNT(*)
FROM dbo.SOLICITUDES_AYUDA WHERE prioridad IS NULL OR prioridad COLLATE Latin1_General_100_CS_AS NOT IN ('Alta', 'Media', 'Baja') GROUP BY prioridad
UNION ALL
SELECT N'OFERTAS_AYUDA.estado', estado, COUNT(*)
FROM dbo.OFERTAS_AYUDA WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN ('Disponible', 'En proceso', 'Finalizada') GROUP BY estado
UNION ALL
SELECT N'AYUDAS.estado', estado, COUNT(*)
FROM dbo.AYUDAS WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN ('En proceso', 'Finalizada', 'Cancelada') GROUP BY estado
UNION ALL
SELECT N'DONACIONES.estado', estado, COUNT(*)
FROM dbo.DONACIONES WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN ('Disponible', 'En proceso', 'Entregada') GROUP BY estado
UNION ALL
SELECT N'MASCOTAS.estado', estado, COUNT(*)
FROM dbo.MASCOTAS WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN (N'Perdida', N'Encontrada', N'En adopci' + NCHAR(243) + N'n') GROUP BY estado
UNION ALL
SELECT N'REPORTES_COMUNITARIOS.estado', estado, COUNT(*)
FROM dbo.REPORTES_COMUNITARIOS WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN ('Pendiente', 'En seguimiento', 'Resuelto') GROUP BY estado
UNION ALL
SELECT N'ACTIVIDADES.estado', estado, COUNT(*)
FROM dbo.ACTIVIDADES WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN ('Programada', 'En curso', 'Finalizada', 'Cancelada') GROUP BY estado
UNION ALL
SELECT N'PARTICIPANTES_ACTIVIDAD.estado', estado, COUNT(*)
FROM dbo.PARTICIPANTES_ACTIVIDAD WHERE estado IS NULL OR estado COLLATE Latin1_General_100_CS_AS NOT IN (N'Inscrito', N'Asisti' + NCHAR(243), N'Cancelado') GROUP BY estado;
GO

/* 6. Departamentos fuera del catálogo (deberían ser 0 filas) */
SELECT N'USUARIOS' AS tabla, u.departamento AS valor, COUNT(*) AS registros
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

/* 7. Solicitudes cuya ubicación pertenece a otro departamento (deberían ser 0 filas) */
SELECT s.id_solicitud, s.titulo, d.nombre AS departamento_solicitud, u.departamento AS departamento_ubicacion
FROM dbo.SOLICITUDES_AYUDA s
INNER JOIN dbo.UBICACIONES u ON u.id_ubicacion = s.id_ubicacion
LEFT JOIN dbo.DEPARTAMENTOS d ON d.id_departamento = s.id_departamento
WHERE u.departamento IS NOT NULL
  AND (d.nombre IS NULL OR d.nombre COLLATE DATABASE_DEFAULT <> u.departamento COLLATE DATABASE_DEFAULT);
GO

/* 8. Consistencia de solicitudes, ofertas y ayudas (deberían ser 0 filas) */
SELECT a.id_ayuda, s.id_solicitud, s.estado AS estado_solicitud, o.id_oferta, o.estado AS estado_oferta,
       N'Ayuda en proceso: solicitud y oferta deben estar En proceso' AS observacion
FROM dbo.AYUDAS a
LEFT JOIN dbo.SOLICITUDES_AYUDA s ON s.id_solicitud = a.id_solicitud
LEFT JOIN dbo.OFERTAS_AYUDA o ON o.id_oferta = a.id_oferta
WHERE a.estado = 'En proceso'
  AND (ISNULL(s.estado, '') <> 'En proceso' OR ISNULL(o.estado, '') <> 'En proceso')
UNION ALL
SELECT NULL, s.id_solicitud, s.estado, NULL, NULL, N'Solicitud En proceso sin ayuda activa'
FROM dbo.SOLICITUDES_AYUDA s
WHERE s.estado = 'En proceso'
  AND NOT EXISTS (SELECT 1 FROM dbo.AYUDAS a WHERE a.id_solicitud = s.id_solicitud AND a.estado = 'En proceso')
UNION ALL
SELECT NULL, NULL, NULL, o.id_oferta, o.estado, N'Oferta En proceso sin ayuda activa'
FROM dbo.OFERTAS_AYUDA o
WHERE o.estado = 'En proceso'
  AND NOT EXISTS (SELECT 1 FROM dbo.AYUDAS a WHERE a.id_oferta = o.id_oferta AND a.estado = 'En proceso')
UNION ALL
SELECT a.id_ayuda, s.id_solicitud, s.estado, o.id_oferta, o.estado, N'Solicitante y oferente son la misma persona'
FROM dbo.AYUDAS a
INNER JOIN dbo.SOLICITUDES_AYUDA s ON s.id_solicitud = a.id_solicitud
INNER JOIN dbo.OFERTAS_AYUDA o ON o.id_oferta = a.id_oferta
WHERE s.id_usuario = o.id_usuario;

SELECT a.id_solicitud, COUNT(*) AS ayudas_activas, N'Más de una ayuda activa para la misma solicitud' AS observacion
FROM dbo.AYUDAS a
WHERE a.estado = 'En proceso'
GROUP BY a.id_solicitud
HAVING COUNT(*) > 1;
GO

/* 9. Seguimiento de donaciones (deberían ser 0 filas, salvo históricos documentados) */
SELECT d.id_donacion, d.titulo, d.estado, d.id_usuario, d.id_usuario_receptor, d.fecha_reserva, d.fecha_entrega,
       CASE
           WHEN d.estado = 'Disponible' AND (d.id_usuario_receptor IS NOT NULL OR d.fecha_reserva IS NOT NULL OR d.fecha_entrega IS NOT NULL)
               THEN N'Disponible con datos de asignación'
           WHEN d.estado = 'En proceso' AND (d.id_usuario_receptor IS NULL OR d.fecha_reserva IS NULL OR d.fecha_entrega IS NOT NULL)
               THEN N'En proceso sin asignación completa'
           WHEN d.estado = 'Entregada' AND (d.id_usuario_receptor IS NULL OR d.fecha_entrega IS NULL)
               THEN N'Entregada sin beneficiario o fecha de entrega (histórico)'
           WHEN d.id_usuario_receptor = d.id_usuario
               THEN N'Donante igual al beneficiario'
       END AS observacion
FROM dbo.DONACIONES d
WHERE (d.estado = 'Disponible' AND (d.id_usuario_receptor IS NOT NULL OR d.fecha_reserva IS NOT NULL OR d.fecha_entrega IS NOT NULL))
   OR (d.estado = 'En proceso' AND (d.id_usuario_receptor IS NULL OR d.fecha_reserva IS NULL OR d.fecha_entrega IS NOT NULL))
   OR (d.estado = 'Entregada' AND (d.id_usuario_receptor IS NULL OR d.fecha_entrega IS NULL))
   OR d.id_usuario_receptor = d.id_usuario;
GO

/* 10. Reportes comunitarios (deberían ser 0 filas, salvo históricos sin fecha) */
SELECT r.id_reporte, r.estado, r.fecha, r.fecha_resolucion,
       CASE WHEN r.estado = 'Resuelto' THEN N'Resuelto sin fecha de resolución (histórico)'
            ELSE N'Fecha de resolución en un reporte abierto' END AS observacion
FROM dbo.REPORTES_COMUNITARIOS r
WHERE (r.estado = 'Resuelto' AND r.fecha_resolucion IS NULL)
   OR (r.estado <> 'Resuelto' AND r.fecha_resolucion IS NOT NULL);
GO

/* 11. Actividades con más inscripciones activas que cupos (deberían ser 0 filas) */
SELECT a.id_actividad, a.titulo, a.cupos, COUNT(p.id_participacion) AS participaciones_activas
FROM dbo.ACTIVIDADES a
INNER JOIN dbo.PARTICIPANTES_ACTIVIDAD p
    ON p.id_actividad = a.id_actividad
   AND (p.estado IS NULL OR p.estado IN (N'Inscrito', N'Asisti' + NCHAR(243)))
GROUP BY a.id_actividad, a.titulo, a.cupos
HAVING COUNT(p.id_participacion) > a.cupos;
GO

/* 12. Duplicados en catálogos y relaciones (deberían ser 0 filas) */
SELECT N'CATEGORIAS' AS tabla, nombre AS valor, COUNT(*) AS repeticiones FROM dbo.CATEGORIAS GROUP BY nombre HAVING COUNT(*) > 1
UNION ALL
SELECT N'HABILIDADES', nombre_habilidad, COUNT(*) FROM dbo.HABILIDADES GROUP BY nombre_habilidad HAVING COUNT(*) > 1
UNION ALL
SELECT N'UBICACIONES', CONCAT(direccion, N' | ', departamento), COUNT(*) FROM dbo.UBICACIONES GROUP BY direccion, departamento HAVING COUNT(*) > 1
UNION ALL
SELECT N'PARTICIPANTES_ACTIVIDAD', CONCAT(id_actividad, N' / ', id_usuario), COUNT(*) FROM dbo.PARTICIPANTES_ACTIVIDAD
WHERE id_actividad IS NOT NULL AND id_usuario IS NOT NULL GROUP BY id_actividad, id_usuario HAVING COUNT(*) > 1;
GO
