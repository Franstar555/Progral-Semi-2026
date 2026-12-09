/*
    Promueve una cuenta local ya registrada al rol Administrador.

    1. Reemplaza el correo de ejemplo por el correo de la cuenta local.
    2. Ejecuta este script en bd_comunidadconecta.
    3. Cierra la sesión en Comunidad Conecta e inicia sesión nuevamente.

    Este archivo no contiene ni establece contraseñas.
*/

USE [bd_comunidadconecta];
GO

DECLARE @Correo VARCHAR(100) = 'admin.local@comunidadconecta.test';
DECLARE @Coincidencias INT;

SELECT @Coincidencias = COUNT(*)
FROM dbo.USUARIOS
WHERE correo = @Correo;

IF @Coincidencias = 0
    THROW 50010, 'No existe una cuenta con ese correo. Registra primero la cuenta desde Comunidad Conecta.', 1;

IF @Coincidencias > 1
    THROW 50011, 'Hay más de una cuenta con ese correo. Revisa la restricción de unicidad.', 1;

UPDATE dbo.USUARIOS
SET rol = 'Administrador'
WHERE correo = @Correo;

SELECT id_usuario, nombres, apellidos, correo, rol
FROM dbo.USUARIOS
WHERE correo = @Correo;
GO
