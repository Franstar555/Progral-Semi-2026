USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;

SELECT
    d.id_donacion,
    d.titulo,
    d.estado,
    d.id_usuario AS id_donante,
    LTRIM(RTRIM(ISNULL(donante.nombres, '') + ' ' + ISNULL(donante.apellidos, ''))) AS donante,
    d.id_usuario_receptor,
    LTRIM(RTRIM(ISNULL(beneficiario.nombres, '') + ' ' + ISNULL(beneficiario.apellidos, ''))) AS beneficiario,
    d.fecha_reserva,
    d.fecha_entrega
FROM dbo.DONACIONES d
LEFT JOIN dbo.USUARIOS donante
    ON donante.id_usuario = d.id_usuario
LEFT JOIN dbo.USUARIOS beneficiario
    ON beneficiario.id_usuario = d.id_usuario_receptor
ORDER BY d.id_donacion DESC;
GO

SELECT
    d.id_donacion,
    d.titulo,
    d.estado,
    d.id_usuario_receptor,
    d.fecha_reserva,
    d.fecha_entrega,
    CASE
        WHEN d.estado = 'Disponible'
             AND (d.id_usuario_receptor IS NOT NULL OR d.fecha_reserva IS NOT NULL OR d.fecha_entrega IS NOT NULL)
            THEN 'Disponible con datos de asignación inesperados'
        WHEN d.estado = 'En proceso'
             AND (d.id_usuario_receptor IS NULL OR d.fecha_reserva IS NULL OR d.fecha_entrega IS NOT NULL)
            THEN 'En proceso sin asignación completa'
        WHEN d.estado = 'Entregada'
             AND (d.id_usuario_receptor IS NULL OR d.fecha_reserva IS NULL OR d.fecha_entrega IS NULL)
            THEN 'Entrega histórica sin seguimiento completo'
        ELSE 'Consistente'
    END AS diagnostico
FROM dbo.DONACIONES d
WHERE
    (d.estado = 'Disponible' AND (d.id_usuario_receptor IS NOT NULL OR d.fecha_reserva IS NOT NULL OR d.fecha_entrega IS NOT NULL))
    OR (d.estado = 'En proceso' AND (d.id_usuario_receptor IS NULL OR d.fecha_reserva IS NULL OR d.fecha_entrega IS NOT NULL))
    OR (d.estado = 'Entregada' AND (d.id_usuario_receptor IS NULL OR d.fecha_reserva IS NULL OR d.fecha_entrega IS NULL));
GO

SELECT
    fk.name AS clave_foranea,
    OBJECT_NAME(fkc.parent_object_id) AS tabla_origen,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS columna_origen,
    OBJECT_NAME(fkc.referenced_object_id) AS tabla_destino,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS columna_destino
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc
    ON fkc.constraint_object_id = fk.object_id
WHERE fk.parent_object_id = OBJECT_ID(N'dbo.DONACIONES')
ORDER BY fk.name;
GO
