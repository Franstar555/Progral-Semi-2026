/*
    Datos iniciales de referencia para Comunidad Conecta.

    Incluye exclusivamente catálogos compartidos:
      - 5 categorías confirmadas en la base original.
      - 4 habilidades confirmadas en la base original.

    No incluye usuarios, contraseñas, publicaciones, ubicaciones,
    mensajes, fotografías ni otros datos personales.

    El script es idempotente: puede ejecutarse más de una vez sin
    duplicar categorías ni habilidades. Completa descripciones que
    estén vacías, pero no sobrescribe descripciones ya existentes.
*/

USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.CATEGORIAS', N'U') IS NULL OR OBJECT_ID(N'dbo.HABILIDADES', N'U') IS NULL
BEGIN
    RAISERROR(N'No existen CATEGORIAS o HABILIDADES. Ejecute primero ComunidadConecta_Schema.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Categorias TABLE
(
    nombre NVARCHAR(50) NOT NULL,
    descripcion NVARCHAR(150) NOT NULL
);

INSERT INTO @Categorias (nombre, descripcion)
VALUES
    (N'Emergencias', N'Solicitudes de ayuda urgente por desastres o accidentes'),
    (N'Tecnología', N'Apoyo con equipos informáticos y herramientas digitales'),
    (N'Transporte', N'Traslado de personas o entrega de suministros'),
    (N'Alimentos', N'Donación y entrega de víveres'),
    (N'Comunitario', N'Actividades y mejoras para la comunidad');

-- Insertar solamente las categorías que todavía no existen.
INSERT INTO dbo.CATEGORIAS (nombre, descripcion, estado)
SELECT
    v.nombre,
    v.descripcion,
    1
FROM @Categorias AS v
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.CATEGORIAS AS c
    WHERE LOWER(LTRIM(RTRIM(c.nombre))) = LOWER(v.nombre)
);

-- Completar descripciones faltantes sin sobrescribir textos existentes.
UPDATE c
SET c.descripcion = v.descripcion
FROM dbo.CATEGORIAS AS c
INNER JOIN @Categorias AS v
    ON LOWER(LTRIM(RTRIM(c.nombre))) = LOWER(v.nombre)
WHERE c.descripcion IS NULL
   OR LTRIM(RTRIM(c.descripcion)) = '';
GO

DECLARE @Habilidades TABLE
(
    nombre_habilidad NVARCHAR(50) NOT NULL
);

INSERT INTO @Habilidades (nombre_habilidad)
VALUES
    (N'Carpintería'),
    (N'Electricidad'),
    (N'Primeros auxilios'),
    (N'Docencia');

-- Insertar solamente las habilidades que todavía no existen.
INSERT INTO dbo.HABILIDADES (nombre_habilidad)
SELECT v.nombre_habilidad
FROM @Habilidades AS v
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.HABILIDADES AS h
    WHERE LOWER(LTRIM(RTRIM(h.nombre_habilidad))) = LOWER(v.nombre_habilidad)
);
GO

-- Mostrar los catálogos resultantes para facilitar la comprobación.
SELECT id_categoria, nombre, descripcion, estado
FROM dbo.CATEGORIAS
WHERE nombre IN
    ('Emergencias', 'Tecnología', 'Transporte', 'Alimentos', 'Comunitario')
ORDER BY id_categoria;

SELECT id_habilidad, nombre_habilidad
FROM dbo.HABILIDADES
WHERE nombre_habilidad IN
    ('Carpintería', 'Electricidad', 'Primeros auxilios', 'Docencia')
ORDER BY id_habilidad;
GO

SET NOEXEC OFF;
GO
