# Base de datos de Comunidad Conecta

La base se llama `bd_comunidadconecta` y en desarrollo se usa con `(localdb)\MSSQLLocalDB`. La carpeta `database/` permite crearla desde cero o actualizar una base existente sin borrar datos. Ningún script contiene usuarios, contraseñas ni datos personales.

> **Estado:** los scripts se revisaron de forma estática (estructura de lotes, transacciones y guardas), pero **no se ejecutaron** porque el entorno donde se preparó la entrega no tenía SQL Server. Ejecútelos primero en una copia o después de un respaldo, como se indica abajo.

## Scripts

| Script | Tipo | ¿Modifica? | Uso |
|---|---|---|---|
| `ComunidadConecta_Schema.sql` | Creación | Sí (solo base nueva) | Crea la base si no existe y las 15 tablas con claves, restricciones, índices, valores predeterminados y los 14 departamentos. Si alguna tabla ya existe, se detiene sin cambiar nada. |
| `DatosIniciales_Categorias.sql` | Catálogos | Sí (solo inserta faltantes) | Agrega 5 categorías y 4 habilidades de referencia sin duplicarlas. Se puede volver a ejecutar. |
| `Actualizacion_Solicitudes_Departamentos_Prioridad.sql` | Actualización 1 | Sí | Crea `DEPARTAMENTOS` y su catálogo, y agrega `id_departamento` y prioridad a `SOLICITUDES_AYUDA`. |
| `Actualizacion_ComunidadConecta_Rubrica.sql` | Actualización 2 | Sí | Agrega `REPORTES_COMUNITARIOS.fecha_resolucion`, índices analíticos y la unicidad de categorías, habilidades e inscripciones. Si hay duplicados, los muestra y se detiene. |
| `Actualizacion_Donaciones_Entrega.sql` | Actualización 3 | Sí | Agrega beneficiario (`id_usuario_receptor`), `fecha_reserva` y `fecha_entrega` a `DONACIONES`. |
| `Actualizacion_ComunidadConecta_Integridad.sql` | Actualización 4 | Sí | Unifica la escritura de estados, normaliza departamentos al catálogo, crea las FK hacia `DEPARTAMENTOS`, corrige valores predeterminados y agrega restricciones CHECK. |
| `PromoverUsuarioAdministrador.sql` | Utilidad | Sí (una cuenta) | Cambia a `Administrador` la cuenta cuyo correo escriba en el script. |
| `Verificacion_ComunidadConecta_Integridad.sql` | Verificación | No | Resume tablas, claves, restricciones y datos que no cumplen las reglas. |
| `Verificacion_ComunidadConecta_Rubrica.sql` | Verificación | No | Revisa índices, duplicados y la coherencia de los estados de ayudas. |
| `Verificacion_Donaciones_Entrega.sql` | Verificación | No | Lista donaciones antiguas sin beneficiario o sin fechas de seguimiento. |
| `Verificacion_Solicitudes_Departamentos.sql` | Verificación | No | Revisa departamentos y prioridades de las solicitudes. |

Todos los archivos se guardan en UTF-8 con BOM para que SSMS y `sqlcmd` lean bien las tildes. Cada script de actualización comienza con `USE [bd_comunidadconecta]`, comprueba sus requisitos previos y, si algo falla, revierte el paso en curso y detiene el resto del archivo (`SET NOEXEC ON`), por lo que no muestra un mensaje de éxito falso.

## Respaldo (antes de actualizar)

En SSMS, conectado a `(localdb)\MSSQLLocalDB`:

```sql
BACKUP DATABASE [bd_comunidadconecta]
TO DISK = N'C:\Respaldos\bd_comunidadconecta_antes_de_actualizar.bak'
WITH INIT, COPY_ONLY;
```

Cree antes la carpeta `C:\Respaldos`. Para volver al estado anterior: `RESTORE DATABASE [bd_comunidadconecta] FROM DISK = N'C:\Respaldos\bd_comunidadconecta_antes_de_actualizar.bak' WITH REPLACE;` (cierre antes la aplicación).

## Instalación nueva

En SSMS abra y ejecute, en este orden:

1. `ComunidadConecta_Schema.sql`
2. `DatosIniciales_Categorias.sql`
3. `Verificacion_ComunidadConecta_Integridad.sql` (comprobación)

Con `sqlcmd` desde la carpeta del proyecto (`-b` detiene la ejecución ante un error):

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\ComunidadConecta_Schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\DatosIniciales_Categorias.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -i database\Verificacion_ComunidadConecta_Integridad.sql
```

El esquema ya incluye todo lo que agregan los scripts de actualización, así que no es necesario ejecutarlos en una base nueva.

## Actualizar una base existente

Después del respaldo, ejecute en este orden:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\Actualizacion_Solicitudes_Departamentos_Prioridad.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\Actualizacion_ComunidadConecta_Rubrica.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\Actualizacion_Donaciones_Entrega.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\Actualizacion_ComunidadConecta_Integridad.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\DatosIniciales_Categorias.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -i database\Verificacion_ComunidadConecta_Integridad.sql
```

Todos son incrementales: comprueban si cada cambio ya existe y se pueden volver a ejecutar.

### Si un script informa datos que debe revisar

Los scripts **no borran ni inventan datos**. Cuando los datos existentes impiden un cambio, lo informan y lo omiten:

- **Duplicados** (actualización 2): muestra categorías, habilidades o inscripciones repetidas y se detiene. Corrija o unifique esos registros y vuelva a ejecutar.
- **Departamentos fuera del catálogo** (actualización 4, paso 3): muestra los valores de `USUARIOS.departamento` o `UBICACIONES.departamento` que no coinciden con los 14 departamentos. La clave foránea correspondiente se omite. Corrija el departamento desde **Usuarios**, **Mi perfil** o **Ubicaciones** y vuelva a ejecutar el script.
- **Restricción CHECK omitida** (actualización 4, paso 5): lista la restricción y la cantidad de filas que no la cumplen. Revise esos registros con `Verificacion_ComunidadConecta_Integridad.sql`, corríjalos desde la aplicación y vuelva a ejecutar.

La aplicación funciona aunque falte alguna FK o CHECK, porque valida las mismas reglas en el servidor; las restricciones de base de datos son una segunda barrera.

## Estructura resultante

- **15 tablas:** `USUARIOS`, `DEPARTAMENTOS`, `CATEGORIAS`, `HABILIDADES`, `USUARIO_HABILIDADES`, `UBICACIONES`, `SOLICITUDES_AYUDA`, `OFERTAS_AYUDA`, `AYUDAS`, `DONACIONES`, `MASCOTAS`, `REPORTES_COMUNITARIOS`, `ACTIVIDADES`, `PARTICIPANTES_ACTIVIDAD` y `MENSAJES`.
- **28 claves foráneas** en el esquema completo, entre ellas `DONACIONES.id_usuario_receptor → USUARIOS`, `SOLICITUDES_AYUDA.id_departamento → DEPARTAMENTOS` y las de `USUARIOS.departamento` y `UBICACIONES.departamento` hacia `DEPARTAMENTOS(nombre)` con `ON UPDATE CASCADE`.
- **Unicidad:** correo de usuario, nombre de departamento, nombre de categoría, nombre de habilidad y el par actividad–usuario en `PARTICIPANTES_ACTIVIDAD`.
- **16 restricciones CHECK:** dominios de rol, estados, prioridad, cupos positivos, coordenadas válidas, donante distinto del beneficiario, fecha de entrega posterior a la reserva y fecha de resolución solo en reportes `Resuelto`.
- **Índices** para las consultas del Centro de reportes y las búsquedas por usuario, estado y fecha.

La justificación de normalización está en [`ANALISIS_3FN.md`](ANALISIS_3FN.md).

### Estados válidos

| Entidad | Estados |
|---|---|
| Solicitud | Pendiente, Activa, En proceso, Resuelta, Cancelada |
| Oferta | Disponible, En proceso, Finalizada |
| Ayuda | En proceso, Finalizada, Cancelada |
| Donación | Disponible, En proceso, Entregada |
| Reporte comunitario | Pendiente, En seguimiento, Resuelto |
| Mascota | Perdida, Encontrada, En adopción |
| Actividad | Programada, En curso, Finalizada, Cancelada |
| Participación | Inscrito, Asistió, Cancelado |
| Prioridad | Alta, Media, Baja |
| Rol | Administrador, Ciudadano |

## Cadena de conexión

`appsettings.json` usa:

```text
Server=(localdb)\MSSQLLocalDB;Database=bd_comunidadconecta;Integrated Security=True;TrustServerCertificate=True;
```

Si usa otra instancia, cambie solo el servidor en su copia local (por ejemplo `Server=localhost\SQLEXPRESS`). No guarde contraseñas ni secretos en `appsettings.json`; use User Secrets o `appsettings.Development.json`, que no se versiona.

## Cuentas para la demostración

1. Registre dos cuentas desde la aplicación (ambas nacen con rol `Ciudadano`).
2. Escriba el correo de una de ellas en `PromoverUsuarioAdministrador.sql` y ejecútelo.
3. Inicie sesión de nuevo con la cuenta promovida.

## Catálogos incluidos

- **Departamentos (14):** Ahuachapán, Cabañas, Chalatenango, Cuscatlán, La Libertad, La Paz, La Unión, Morazán, San Miguel, San Salvador, San Vicente, Santa Ana, Sonsonate y Usulután.
- **Categorías (5):** Emergencias, Tecnología, Transporte, Alimentos y Comunitario.
- **Habilidades (4):** Carpintería, Electricidad, Primeros auxilios y Docencia.

Las ubicaciones no se incluyen: cada institución registra las suyas en **Ubicaciones**, y los reportes que envían los ciudadanos crean su ubicación automáticamente con la dirección y el departamento indicados.

## Datos que no se incluyen

Usuarios, contraseñas, publicaciones, mensajes, inscripciones, fotografías ni archivos `.mdf`, `.ldf` o `.bak`. Cada equipo crea sus propios datos de prueba.
