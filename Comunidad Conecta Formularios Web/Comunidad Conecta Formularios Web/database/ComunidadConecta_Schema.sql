/*
    Comunidad Conecta
    Esquema completo para una instalación nueva (sin datos personales).

    Uso:
      1. Ejecutar este archivo en SQL Server 2019 o posterior (Express,
         Developer o LocalDB), conectado a la instancia que usará la
         aplicación.
      2. Ejecutar después DatosIniciales_Categorias.sql.

    El script crea la base bd_comunidadconecta si no existe y genera las
    15 tablas con sus claves primarias, claves foráneas, restricciones
    UNIQUE y CHECK, índices y valores predeterminados.

    Protección: si la base ya contiene alguna de las tablas del sistema,
    el script se detiene sin modificar nada. Para actualizar una base
    existente utilice los scripts Actualizacion_*.sql en el orden indicado
    en README_DATABASE.md.
*/

IF DB_ID(N'bd_comunidadconecta') IS NULL
BEGIN
    CREATE DATABASE [bd_comunidadconecta];
END
GO

USE [bd_comunidadconecta];
GO

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.tables
    WHERE schema_id = SCHEMA_ID(N'dbo')
      AND name IN
      (
          N'ACTIVIDADES', N'AYUDAS', N'CATEGORIAS', N'DEPARTAMENTOS',
          N'DONACIONES', N'HABILIDADES', N'MASCOTAS', N'MENSAJES',
          N'OFERTAS_AYUDA', N'PARTICIPANTES_ACTIVIDAD',
          N'REPORTES_COMUNITARIOS', N'SOLICITUDES_AYUDA',
          N'UBICACIONES', N'USUARIO_HABILIDADES', N'USUARIOS'
      )
)
BEGIN
    RAISERROR(N'La base bd_comunidadconecta ya contiene tablas de Comunidad Conecta. No se realizó ningún cambio. Para una base existente utilice los scripts Actualizacion_*.sql.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ===================== Catálogo de departamentos ===================== */

CREATE TABLE [dbo].[DEPARTAMENTOS]
(
    [id_departamento] [int] IDENTITY(1,1) NOT NULL,
    [nombre] [varchar](50) NOT NULL,
    CONSTRAINT [PK_DEPARTAMENTOS] PRIMARY KEY CLUSTERED ([id_departamento] ASC),
    CONSTRAINT [UQ_DEPARTAMENTOS_Nombre] UNIQUE ([nombre])
);
GO

INSERT INTO [dbo].[DEPARTAMENTOS] ([nombre]) VALUES
('Ahuachapán'),
('Cabañas'),
('Chalatenango'),
('Cuscatlán'),
('La Libertad'),
('La Paz'),
('La Unión'),
('Morazán'),
('San Miguel'),
('San Salvador'),
('San Vicente'),
('Santa Ana'),
('Sonsonate'),
('Usulután');
GO

/* ===================== Entidades principales ===================== */

CREATE TABLE [dbo].[USUARIOS]
(
    [id_usuario] [int] IDENTITY(1,1) NOT NULL,
    [nombres] [varchar](50) NOT NULL,
    [apellidos] [varchar](50) NOT NULL,
    [correo] [varchar](100) NOT NULL,
    [contrasena] [varchar](255) NOT NULL,
    [telefono] [varchar](15) NULL,
    [departamento] [varchar](50) NULL,
    [direccion] [varchar](150) NULL,
    [biografia] [varchar](1000) NULL,
    [foto] [varchar](255) NULL,
    [rol] [varchar](20) NULL CONSTRAINT [DF_USUARIOS_rol] DEFAULT ('Ciudadano'),
    [fecha_registro] [datetime] NULL CONSTRAINT [DF_USUARIOS_fecha_registro] DEFAULT (getdate()),
    CONSTRAINT [PK_USUARIOS] PRIMARY KEY CLUSTERED ([id_usuario] ASC),
    CONSTRAINT [UQ_USUARIOS_Correo] UNIQUE NONCLUSTERED ([correo] ASC),
    CONSTRAINT [CK_USUARIOS_Rol] CHECK ([rol] IN ('Administrador', 'Ciudadano'))
);
GO

CREATE TABLE [dbo].[CATEGORIAS]
(
    [id_categoria] [int] IDENTITY(1,1) NOT NULL,
    [nombre] [varchar](50) NOT NULL,
    [descripcion] [varchar](150) NULL,
    [estado] [bit] NULL CONSTRAINT [DF_CATEGORIAS_estado] DEFAULT ((1)),
    CONSTRAINT [PK_CATEGORIAS] PRIMARY KEY CLUSTERED ([id_categoria] ASC)
);
GO

CREATE TABLE [dbo].[HABILIDADES]
(
    [id_habilidad] [int] IDENTITY(1,1) NOT NULL,
    [nombre_habilidad] [varchar](50) NOT NULL,
    CONSTRAINT [PK_HABILIDADES] PRIMARY KEY CLUSTERED ([id_habilidad] ASC)
);
GO

CREATE TABLE [dbo].[USUARIO_HABILIDADES]
(
    [id_usuario] [int] NOT NULL,
    [id_habilidad] [int] NOT NULL,
    CONSTRAINT [PK_USUARIO_HABILIDADES] PRIMARY KEY CLUSTERED ([id_usuario] ASC, [id_habilidad] ASC)
);
GO

CREATE TABLE [dbo].[UBICACIONES]
(
    [id_ubicacion] [int] IDENTITY(1,1) NOT NULL,
    [direccion] [varchar](150) NOT NULL,
    [departamento] [varchar](50) NULL,
    [latitud] [decimal](10, 7) NULL,
    [longitud] [decimal](10, 7) NULL,
    CONSTRAINT [PK_UBICACIONES] PRIMARY KEY CLUSTERED ([id_ubicacion] ASC),
    CONSTRAINT [CK_UBICACIONES_Latitud] CHECK ([latitud] IS NULL OR [latitud] BETWEEN -90 AND 90),
    CONSTRAINT [CK_UBICACIONES_Longitud] CHECK ([longitud] IS NULL OR [longitud] BETWEEN -180 AND 180)
);
GO

CREATE TABLE [dbo].[SOLICITUDES_AYUDA]
(
    [id_solicitud] [int] IDENTITY(1,1) NOT NULL,
    [id_usuario] [int] NULL,
    [id_categoria] [int] NULL,
    [id_departamento] [int] NULL,
    [id_ubicacion] [int] NULL,
    [titulo] [varchar](100) NOT NULL,
    [descripcion] [varchar](500) NOT NULL,
    [fecha_publicacion] [datetime] NULL CONSTRAINT [DF_SOLICITUDES_AYUDA_fecha_publicacion] DEFAULT (getdate()),
    [prioridad] [varchar](20) NULL CONSTRAINT [DF_SOLICITUDES_AYUDA_prioridad] DEFAULT ('Media'),
    [estado] [varchar](20) NULL CONSTRAINT [DF_Solicitudes_Estado] DEFAULT ('Pendiente'),
    CONSTRAINT [PK_SOLICITUDES_AYUDA] PRIMARY KEY CLUSTERED ([id_solicitud] ASC),
    CONSTRAINT [CK_SOLICITUDES_AYUDA_Prioridad] CHECK ([prioridad] IN ('Alta', 'Media', 'Baja')),
    CONSTRAINT [CK_SOLICITUDES_AYUDA_Estado] CHECK ([estado] IN ('Pendiente', 'Activa', 'En proceso', 'Resuelta', 'Cancelada'))
);
GO

CREATE TABLE [dbo].[OFERTAS_AYUDA]
(
    [id_oferta] [int] IDENTITY(1,1) NOT NULL,
    [id_usuario] [int] NULL,
    [id_categoria] [int] NULL,
    [id_ubicacion] [int] NULL,
    [titulo] [varchar](100) NOT NULL,
    [descripcion] [varchar](500) NOT NULL,
    [fecha_publicacion] [datetime] NULL CONSTRAINT [DF_OFERTAS_AYUDA_fecha_publicacion] DEFAULT (getdate()),
    [estado] [varchar](20) NULL CONSTRAINT [DF_OFERTAS_AYUDA_estado] DEFAULT ('Disponible'),
    CONSTRAINT [PK_OFERTAS_AYUDA] PRIMARY KEY CLUSTERED ([id_oferta] ASC),
    CONSTRAINT [CK_OFERTAS_AYUDA_Estado] CHECK ([estado] IN ('Disponible', 'En proceso', 'Finalizada'))
);
GO

CREATE TABLE [dbo].[AYUDAS]
(
    [id_ayuda] [int] IDENTITY(1,1) NOT NULL,
    [id_solicitud] [int] NULL,
    [id_oferta] [int] NULL,
    [fecha] [datetime] NULL CONSTRAINT [DF_AYUDAS_fecha] DEFAULT (getdate()),
    [estado] [varchar](20) NULL CONSTRAINT [DF_AYUDAS_Estado] DEFAULT ('En proceso'),
    CONSTRAINT [PK_AYUDAS] PRIMARY KEY CLUSTERED ([id_ayuda] ASC),
    CONSTRAINT [CK_AYUDAS_Estado] CHECK ([estado] IN ('En proceso', 'Finalizada', 'Cancelada'))
);
GO

CREATE TABLE [dbo].[DONACIONES]
(
    [id_donacion] [int] IDENTITY(1,1) NOT NULL,
    [id_usuario] [int] NULL,
    [id_categoria] [int] NULL,
    [id_ubicacion] [int] NULL,
    [titulo] [varchar](100) NOT NULL,
    [descripcion] [varchar](500) NOT NULL,
    [fecha_publicacion] [datetime] NULL CONSTRAINT [DF_DONACIONES_fecha_publicacion] DEFAULT (getdate()),
    [estado] [varchar](20) NULL CONSTRAINT [DF_DONACIONES_estado] DEFAULT ('Disponible'),
    [id_usuario_receptor] [int] NULL,
    [fecha_reserva] [datetime] NULL,
    [fecha_entrega] [datetime] NULL,
    CONSTRAINT [PK_DONACIONES] PRIMARY KEY CLUSTERED ([id_donacion] ASC),
    CONSTRAINT [CK_DONACIONES_Estado] CHECK ([estado] IN ('Disponible', 'En proceso', 'Entregada')),
    CONSTRAINT [CK_DONACIONES_DonanteDistinto] CHECK ([id_usuario_receptor] IS NULL OR [id_usuario] IS NULL OR [id_usuario_receptor] <> [id_usuario]),
    CONSTRAINT [CK_DONACIONES_FechasSeguimiento] CHECK ([fecha_entrega] IS NULL OR [fecha_reserva] IS NULL OR [fecha_entrega] >= [fecha_reserva])
);
GO

CREATE TABLE [dbo].[MASCOTAS]
(
    [id_mascota] [int] IDENTITY(1,1) NOT NULL,
    [id_usuario] [int] NULL,
    [id_ubicacion] [int] NULL,
    [nombre] [varchar](50) NULL,
    [tipo] [varchar](30) NOT NULL,
    [raza] [varchar](50) NULL,
    [color] [varchar](50) NULL,
    [descripcion] [varchar](500) NULL,
    [foto] [varchar](255) NULL,
    [estado] [varchar](20) NULL CONSTRAINT [DF_MASCOTAS_Estado] DEFAULT ('Perdida'),
    [fecha_reporte] [datetime] NULL CONSTRAINT [DF_MASCOTAS_fecha_reporte] DEFAULT (getdate()),
    CONSTRAINT [PK_MASCOTAS] PRIMARY KEY CLUSTERED ([id_mascota] ASC),
    CONSTRAINT [CK_MASCOTAS_Estado] CHECK ([estado] IN (N'Perdida', N'Encontrada', N'En adopci' + NCHAR(243) + N'n'))
);
GO

CREATE TABLE [dbo].[REPORTES_COMUNITARIOS]
(
    [id_reporte] [int] IDENTITY(1,1) NOT NULL,
    [id_usuario] [int] NULL,
    [id_categoria] [int] NULL,
    [id_ubicacion] [int] NULL,
    [descripcion] [varchar](500) NOT NULL,
    [estado] [varchar](20) NULL CONSTRAINT [DF_REPORTES_COMUNITARIOS_estado] DEFAULT ('Pendiente'),
    [fecha] [datetime] NULL CONSTRAINT [DF_REPORTES_COMUNITARIOS_fecha] DEFAULT (getdate()),
    [fecha_resolucion] [datetime] NULL,
    CONSTRAINT [PK_REPORTES_COMUNITARIOS] PRIMARY KEY CLUSTERED ([id_reporte] ASC),
    CONSTRAINT [CK_REPORTES_COMUNITARIOS_Estado] CHECK ([estado] IN ('Pendiente', 'En seguimiento', 'Resuelto')),
    CONSTRAINT [CK_REPORTES_COMUNITARIOS_Resolucion] CHECK ([fecha_resolucion] IS NULL OR [estado] = 'Resuelto')
);
GO

CREATE TABLE [dbo].[ACTIVIDADES]
(
    [id_actividad] [int] IDENTITY(1,1) NOT NULL,
    [id_usuario] [int] NULL,
    [id_ubicacion] [int] NULL,
    [titulo] [varchar](100) NOT NULL,
    [descripcion] [varchar](500) NOT NULL,
    [fecha] [date] NOT NULL,
    [hora] [time](7) NOT NULL,
    [cupos] [int] NOT NULL,
    [estado] [varchar](20) NULL CONSTRAINT [DF_ACTIVIDADES_estado] DEFAULT ('Programada'),
    CONSTRAINT [PK_ACTIVIDADES] PRIMARY KEY CLUSTERED ([id_actividad] ASC),
    CONSTRAINT [CK_ACTIVIDADES_Cupos] CHECK ([cupos] > 0),
    CONSTRAINT [CK_ACTIVIDADES_Estado] CHECK ([estado] IN ('Programada', 'En curso', 'Finalizada', 'Cancelada'))
);
GO

CREATE TABLE [dbo].[PARTICIPANTES_ACTIVIDAD]
(
    [id_participacion] [int] IDENTITY(1,1) NOT NULL,
    [id_actividad] [int] NULL,
    [id_usuario] [int] NULL,
    [fecha_registro] [datetime] NULL CONSTRAINT [DF_PARTICIPANTES_ACTIVIDAD_fecha_registro] DEFAULT (getdate()),
    [estado] [varchar](20) NULL CONSTRAINT [DF_PARTICIPANTES_ACTIVIDAD_estado] DEFAULT ('Inscrito'),
    CONSTRAINT [PK_PARTICIPANTES_ACTIVIDAD] PRIMARY KEY CLUSTERED ([id_participacion] ASC),
    CONSTRAINT [CK_PARTICIPANTES_ACTIVIDAD_Estado] CHECK ([estado] IN (N'Inscrito', N'Asisti' + NCHAR(243), N'Cancelado'))
);
GO

CREATE TABLE [dbo].[MENSAJES]
(
    [id_mensaje] [int] IDENTITY(1,1) NOT NULL,
    [id_emisor] [int] NULL,
    [id_receptor] [int] NULL,
    [mensaje] [varchar](1000) NOT NULL,
    [fecha] [datetime] NULL CONSTRAINT [DF_MENSAJES_fecha] DEFAULT (getdate()),
    [estado] [varchar](20) NULL CONSTRAINT [DF_MENSAJES_estado] DEFAULT ('Enviado'),
    CONSTRAINT [PK_MENSAJES] PRIMARY KEY CLUSTERED ([id_mensaje] ASC)
);
GO

/* ===================== Claves foráneas ===================== */

ALTER TABLE [dbo].[USUARIOS] WITH CHECK ADD CONSTRAINT [FK_USUARIOS_DEPARTAMENTOS]
    FOREIGN KEY ([departamento]) REFERENCES [dbo].[DEPARTAMENTOS] ([nombre]) ON UPDATE CASCADE;
GO
ALTER TABLE [dbo].[UBICACIONES] WITH CHECK ADD CONSTRAINT [FK_UBICACIONES_DEPARTAMENTOS]
    FOREIGN KEY ([departamento]) REFERENCES [dbo].[DEPARTAMENTOS] ([nombre]) ON UPDATE CASCADE;
GO
ALTER TABLE [dbo].[USUARIO_HABILIDADES] WITH CHECK ADD CONSTRAINT [FK_USUARIO_HABILIDADES_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[USUARIO_HABILIDADES] WITH CHECK ADD CONSTRAINT [FK_USUARIO_HABILIDADES_HABILIDADES]
    FOREIGN KEY ([id_habilidad]) REFERENCES [dbo].[HABILIDADES] ([id_habilidad]);
GO
ALTER TABLE [dbo].[SOLICITUDES_AYUDA] WITH CHECK ADD CONSTRAINT [FK_SOLICITUDES_AYUDA_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[SOLICITUDES_AYUDA] WITH CHECK ADD CONSTRAINT [FK_SOLICITUDES_AYUDA_CATEGORIAS]
    FOREIGN KEY ([id_categoria]) REFERENCES [dbo].[CATEGORIAS] ([id_categoria]);
GO
ALTER TABLE [dbo].[SOLICITUDES_AYUDA] WITH CHECK ADD CONSTRAINT [FK_Solicitudes_Departamentos]
    FOREIGN KEY ([id_departamento]) REFERENCES [dbo].[DEPARTAMENTOS] ([id_departamento]);
GO
ALTER TABLE [dbo].[SOLICITUDES_AYUDA] WITH CHECK ADD CONSTRAINT [FK_SOLICITUDES_AYUDA_UBICACIONES]
    FOREIGN KEY ([id_ubicacion]) REFERENCES [dbo].[UBICACIONES] ([id_ubicacion]);
GO
ALTER TABLE [dbo].[OFERTAS_AYUDA] WITH CHECK ADD CONSTRAINT [FK_OFERTAS_AYUDA_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[OFERTAS_AYUDA] WITH CHECK ADD CONSTRAINT [FK_OFERTAS_AYUDA_CATEGORIAS]
    FOREIGN KEY ([id_categoria]) REFERENCES [dbo].[CATEGORIAS] ([id_categoria]);
GO
ALTER TABLE [dbo].[OFERTAS_AYUDA] WITH CHECK ADD CONSTRAINT [FK_OFERTAS_AYUDA_UBICACIONES]
    FOREIGN KEY ([id_ubicacion]) REFERENCES [dbo].[UBICACIONES] ([id_ubicacion]);
GO
ALTER TABLE [dbo].[AYUDAS] WITH CHECK ADD CONSTRAINT [FK_AYUDAS_SOLICITUDES_AYUDA]
    FOREIGN KEY ([id_solicitud]) REFERENCES [dbo].[SOLICITUDES_AYUDA] ([id_solicitud]);
GO
ALTER TABLE [dbo].[AYUDAS] WITH CHECK ADD CONSTRAINT [FK_AYUDAS_OFERTAS_AYUDA]
    FOREIGN KEY ([id_oferta]) REFERENCES [dbo].[OFERTAS_AYUDA] ([id_oferta]);
GO
ALTER TABLE [dbo].[DONACIONES] WITH CHECK ADD CONSTRAINT [FK_DONACIONES_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[DONACIONES] WITH CHECK ADD CONSTRAINT [FK_DONACIONES_USUARIO_RECEPTOR]
    FOREIGN KEY ([id_usuario_receptor]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[DONACIONES] WITH CHECK ADD CONSTRAINT [FK_DONACIONES_CATEGORIAS]
    FOREIGN KEY ([id_categoria]) REFERENCES [dbo].[CATEGORIAS] ([id_categoria]);
GO
ALTER TABLE [dbo].[DONACIONES] WITH CHECK ADD CONSTRAINT [FK_DONACIONES_UBICACIONES]
    FOREIGN KEY ([id_ubicacion]) REFERENCES [dbo].[UBICACIONES] ([id_ubicacion]);
GO
ALTER TABLE [dbo].[MASCOTAS] WITH CHECK ADD CONSTRAINT [FK_MASCOTAS_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[MASCOTAS] WITH CHECK ADD CONSTRAINT [FK_MASCOTAS_UBICACIONES]
    FOREIGN KEY ([id_ubicacion]) REFERENCES [dbo].[UBICACIONES] ([id_ubicacion]);
GO
ALTER TABLE [dbo].[REPORTES_COMUNITARIOS] WITH CHECK ADD CONSTRAINT [FK_REPORTES_COMUNITARIOS_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[REPORTES_COMUNITARIOS] WITH CHECK ADD CONSTRAINT [FK_REPORTES_COMUNITARIOS_CATEGORIAS]
    FOREIGN KEY ([id_categoria]) REFERENCES [dbo].[CATEGORIAS] ([id_categoria]);
GO
ALTER TABLE [dbo].[REPORTES_COMUNITARIOS] WITH CHECK ADD CONSTRAINT [FK_REPORTES_COMUNITARIOS_UBICACIONES]
    FOREIGN KEY ([id_ubicacion]) REFERENCES [dbo].[UBICACIONES] ([id_ubicacion]);
GO
ALTER TABLE [dbo].[ACTIVIDADES] WITH CHECK ADD CONSTRAINT [FK_ACTIVIDADES_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[ACTIVIDADES] WITH CHECK ADD CONSTRAINT [FK_ACTIVIDADES_UBICACIONES]
    FOREIGN KEY ([id_ubicacion]) REFERENCES [dbo].[UBICACIONES] ([id_ubicacion]);
GO
ALTER TABLE [dbo].[PARTICIPANTES_ACTIVIDAD] WITH CHECK ADD CONSTRAINT [FK_PARTICIPANTES_ACTIVIDAD_ACTIVIDADES]
    FOREIGN KEY ([id_actividad]) REFERENCES [dbo].[ACTIVIDADES] ([id_actividad]);
GO
ALTER TABLE [dbo].[PARTICIPANTES_ACTIVIDAD] WITH CHECK ADD CONSTRAINT [FK_PARTICIPANTES_ACTIVIDAD_USUARIOS]
    FOREIGN KEY ([id_usuario]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[MENSAJES] WITH CHECK ADD CONSTRAINT [FK_MENSAJES_EMISOR]
    FOREIGN KEY ([id_emisor]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO
ALTER TABLE [dbo].[MENSAJES] WITH CHECK ADD CONSTRAINT [FK_MENSAJES_RECEPTOR]
    FOREIGN KEY ([id_receptor]) REFERENCES [dbo].[USUARIOS] ([id_usuario]);
GO

/* ===================== Índices únicos y de consulta ===================== */

CREATE UNIQUE NONCLUSTERED INDEX [UX_Categorias_Nombre] ON [dbo].[CATEGORIAS] ([nombre] ASC);
GO
CREATE UNIQUE NONCLUSTERED INDEX [UX_Habilidades_Nombre] ON [dbo].[HABILIDADES] ([nombre_habilidad] ASC);
GO
CREATE UNIQUE NONCLUSTERED INDEX [UX_Participantes_Actividad_Usuario]
    ON [dbo].[PARTICIPANTES_ACTIVIDAD] ([id_actividad] ASC, [id_usuario] ASC)
    WHERE [id_actividad] IS NOT NULL AND [id_usuario] IS NOT NULL;
GO
CREATE NONCLUSTERED INDEX [IX_Usuarios_Departamento] ON [dbo].[USUARIOS] ([departamento]);
GO
CREATE NONCLUSTERED INDEX [IX_Usuarios_FechaRegistro_Rol] ON [dbo].[USUARIOS] ([fecha_registro], [rol]);
GO
CREATE NONCLUSTERED INDEX [IX_Ubicaciones_Departamento] ON [dbo].[UBICACIONES] ([departamento]);
GO
CREATE NONCLUSTERED INDEX [IX_Solicitudes_Usuario] ON [dbo].[SOLICITUDES_AYUDA] ([id_usuario] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_Solicitudes_Fecha_Estado] ON [dbo].[SOLICITUDES_AYUDA] ([fecha_publicacion], [estado])
    INCLUDE ([id_categoria], [id_ubicacion], [prioridad]);
GO
CREATE NONCLUSTERED INDEX [IX_Solicitudes_Departamento_Prioridad] ON [dbo].[SOLICITUDES_AYUDA] ([id_departamento], [prioridad])
    INCLUDE ([estado], [fecha_publicacion], [id_categoria]);
GO
CREATE NONCLUSTERED INDEX [IX_Ofertas_Fecha_Estado] ON [dbo].[OFERTAS_AYUDA] ([fecha_publicacion], [estado])
    INCLUDE ([id_categoria], [id_ubicacion], [id_usuario]);
GO
CREATE NONCLUSTERED INDEX [IX_Ayudas_Fecha_Estado] ON [dbo].[AYUDAS] ([fecha], [estado])
    INCLUDE ([id_solicitud], [id_oferta]);
GO
CREATE NONCLUSTERED INDEX [IX_Donaciones_Usuario] ON [dbo].[DONACIONES] ([id_usuario] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_Donaciones_Receptor_Estado] ON [dbo].[DONACIONES] ([id_usuario_receptor] ASC, [estado] ASC)
    WHERE [id_usuario_receptor] IS NOT NULL;
GO
CREATE NONCLUSTERED INDEX [IX_Donaciones_Fecha_Estado] ON [dbo].[DONACIONES] ([fecha_publicacion], [estado])
    INCLUDE ([id_categoria], [id_ubicacion]);
GO
CREATE NONCLUSTERED INDEX [IX_Mascotas_Usuario] ON [dbo].[MASCOTAS] ([id_usuario] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_Mascotas_Fecha_Estado] ON [dbo].[MASCOTAS] ([fecha_reporte], [estado])
    INCLUDE ([id_ubicacion], [id_usuario]);
GO
CREATE NONCLUSTERED INDEX [IX_Reportes_Fecha_Estado] ON [dbo].[REPORTES_COMUNITARIOS] ([fecha], [estado])
    INCLUDE ([id_categoria], [id_ubicacion], [id_usuario]);
GO
CREATE NONCLUSTERED INDEX [IX_Actividades_Fecha_Estado] ON [dbo].[ACTIVIDADES] ([fecha], [estado])
    INCLUDE ([cupos], [id_ubicacion]);
GO
CREATE NONCLUSTERED INDEX [IX_Participantes_Actividad_Estado] ON [dbo].[PARTICIPANTES_ACTIVIDAD] ([id_actividad], [estado])
    INCLUDE ([id_usuario]);
GO

SELECT N'Esquema creado correctamente. Ejecute ahora DatosIniciales_Categorias.sql.' AS resultado;
SELECT COUNT(*) AS tablas_creadas FROM sys.tables WHERE is_ms_shipped = 0;
SELECT COUNT(*) AS claves_foraneas FROM sys.foreign_keys;
GO

SET NOEXEC OFF;
GO
