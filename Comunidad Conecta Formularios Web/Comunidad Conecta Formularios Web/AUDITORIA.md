# Auditoría y correcciones de Comunidad Conecta

Esta auditoría se hizo sobre el proyecto entregado (ASP.NET Core .NET 10, EF Core 10, SQL Server/LocalDB, HTML/CSS/JS). Se revisaron los 19 controladores, los dos contextos de Entity Framework, las entidades y DTO, las 20 páginas HTML (19 en `Paginas/` más `index.html`) con sus 21 scripts y sus estilos, los 9 scripts SQL y la documentación existente (`README.md`, `README_DATABASE.md`, `ANALISIS_3FN.md` y `MATRIZ_RUBRICA.md`).

## Lo que ya funcionaba y se conservó

- Autenticación por cookies con BCrypt y separación de controladores administrativos y ciudadanos.
- CRUD de usuarios, categorías, mascotas, solicitudes, ofertas, donaciones, reportes comunitarios y actividades.
- Flujo de ayudas (vincular, finalizar, cancelar) con transacción y sincronización de estados.
- Donaciones con asignación de beneficiario, entrega y liberación.
- Centro de reportes con diez consultas, CSV e impresión, y el módulo de recomendaciones «Para mí».
- Perfil con habilidades y carga de fotografía con validación de firma binaria.

No se eliminó ninguna funcionalidad. La entrega queda con 23 controladores, 22 páginas más `index.html`, 24 scripts y 11 scripts SQL. Los contextos de Entity Framework y la cadena de conexión se mantienen.

## Hallazgos y correcciones

Severidad: **C** crítica (impide una función o compromete datos), **A** alta, **M** media, **B** baja.

### Funcionalidad

| # | Hallazgo | Sev. | Corrección | Archivos principales |
|---|---|---|---|---|
| 1 | Ningún código creaba registros en `UBICACIONES`, pero varios formularios exigían una ubicación existente: en una instalación nueva no se podían crear solicitudes, ofertas, actividades ni reportes. | C | CRUD de ubicaciones; ubicación opcional en solicitudes y ofertas; los reportes ciudadanos crean su ubicación (dirección + departamento) automáticamente. | `UbicacionesController.cs`, `ubicaciones.html/js`, `CatalogosServicio.cs` |
| 2 | Editar una solicitud desde administración ponía `id_departamento` en NULL y borraba el dato capturado por el ciudadano. | C | El formulario exige un departamento y el servidor lo valida y conserva. | `SolicitudesController.cs`, `solicitudes.html/js` |
| 3 | El administrador podía fijar cualquier estado de una solicitud sin relación con sus ayudas. | A | El estado depende de las ayudas: con ayuda en proceso queda `En proceso`; con ayuda finalizada, `Resuelta`; `En proceso` solo se asigna al vincular. La interfaz bloquea el selector y explica el motivo. | `SolicitudesController.cs`, `solicitudes.js` |
| 4 | Estados con distintas mayúsculas («En Proceso» frente a «En proceso») hacían fallar filtros y comparaciones. | A | Estados canónicos en `ReglasDominio.cs`, comparación sin distinguir mayúsculas ni tildes en el cliente y unificación de datos en el script de integridad. | `ReglasDominio.cs`, scripts JS, `Actualizacion_ComunidadConecta_Integridad.sql` |
| 5 | El ciudadano podía editar o eliminar solicitudes en proceso o resueltas. | A | El servidor solo permite editar o cancelar solicitudes pendientes o activas sin ayuda en proceso y eliminar las que no tienen ayudas; la interfaz muestra los botones según `puedeEditar`, `puedeCancelar` y `puedeEliminar`. | `CiudadanoSolicitudesController.cs`, `solicitudes-ciudadano.js` |
| 6 | Los ciudadanos no podían registrar reportes comunitarios. | A | Nuevo módulo «Reportar problema» (crear, editar y retirar mientras esté pendiente). | `CiudadanoReportesController.cs`, `reportes-ciudadano.html/js` |
| 7 | No existía mantenimiento de habilidades ni de ubicaciones. | A | Dos CRUD nuevos con búsqueda, filtros y borrado protegido. | `HabilidadesController.cs`, `UbicacionesController.cs`, páginas y scripts |
| 8 | El administrador no podía ver los participantes de una actividad ni registrar asistencia. | M | Ventana de participantes con cambio a Asistió, Inscrito o Cancelado (respetando cupos y fecha). | `ActividadesController.cs`, `actividades.html/js` |
| 9 | Un ciudadano podía inscribirse en actividades con fecha pasada. | M | Validación de fecha y estado en el servidor dentro de una transacción `Serializable`. | `CiudadanoActividadesController.cs` |
| 10 | Una ayuda podía vincular la solicitud y la oferta de la misma persona. | M | Validación en el servidor; la interfaz solo lista ofertas de otras personas y prioriza la misma categoría. | `AyudasController.cs`, `ofrecer-ayuda.js` |

### Base de datos

| # | Hallazgo | Sev. | Corrección |
|---|---|---|---|
| 11 | `Actualizacion_Solicitudes_Departamentos_Prioridad.sql` no tenía `USE` y usaba una columna recién agregada en el mismo lote (error 207). | A | `USE`, SQL dinámico para las instrucciones dependientes y detención con `NOEXEC`. |
| 12 | `Actualizacion_ComunidadConecta_Rubrica.sql` usaba `THROW`, que solo detiene el lote actual; los siguientes se ejecutaban y el mensaje final indicaba éxito. | A | Detención real del archivo con `SET NOEXEC ON` y diagnóstico de duplicados. |
| 13 | `USUARIOS.departamento` y `UBICACIONES.departamento` eran texto libre sin relación con `DEPARTAMENTOS`. | A | Normalización al catálogo y FK hacia `DEPARTAMENTOS(nombre)` (`ON UPDATE CASCADE`); selección desde el catálogo en la aplicación. |
| 14 | Valores predeterminados distintos de los que usa la aplicación (`AYUDAS` «En Proceso», `MASCOTAS` «Perdido»). | M | Valores corregidos a «En proceso» y «Perdida». |
| 15 | Sin restricciones de dominio para roles, estados, prioridades, cupos ni donante distinto del beneficiario. | M | 16 restricciones `CHECK`, creadas solo si los datos existentes las cumplen. |
| 16 | Scripts con tildes sin BOM (riesgo de caracteres dañados según la herramienta). | B | Todos los `.sql` se guardan en UTF-8 con BOM. |

El esquema completo (`ComunidadConecta_Schema.sql`) se reescribió para una instalación nueva con todos estos cambios y con una guarda que se detiene si la base ya tiene tablas.

### Seguridad

| # | Hallazgo | Sev. | Corrección |
|---|---|---|---|
| 17 | El diagnóstico de base de datos (en `WeatherForecastController.cs`) mostraba `ex.Message` sin autenticación. | A | `DiagnosticoController.cs` solo informa si hay conexión; el detalle va al registro del servidor. |
| 18 | El registro, la edición de usuarios, el perfil y las mascotas aceptaban cualquier ruta o URL externa como fotografía. | A | La fotografía solo se asigna mediante la carga validada (`/uploads/...`); la edición administrativa solo permite conservarla o quitarla y el registro la deja vacía. |
| 19 | `sesion.js` mostraba avatares desde URL externas. | M | Solo se usan rutas locales. |
| 20 | Una cuenta eliminada, degradada o con contraseña cambiada conservaba acceso hasta 2 horas. | A | Validación del principal en cada solicitud (rol y sello del hash de la contraseña). |
| 21 | Sin límite de intentos de inicio de sesión ni de registro. | M | Limitador por IP: 10 inicios de sesión por minuto y 20 registros por hora. |
| 22 | Sin cabeceras de seguridad ni comprobación de origen. | M | CSP, `nosniff`, `frame-ancestors 'none'`, `Referrer-Policy` y verificación de `Origin`/`Referer` en métodos que modifican datos. |
| 23 | La validación automática devolvía mensajes en inglés. | B | Respuesta uniforme en español con `mensaje` y `errores`. |
| 24 | Un hash de contraseña inválido en la base provocaba error 500 al iniciar sesión. | M | Se trata como credencial incorrecta. |
| 25 | El departamento del perfil era texto libre y alteraba las recomendaciones. | M | Selección desde el catálogo y validación en el servidor. |

### Interfaz

| # | Hallazgo | Sev. | Corrección |
|---|---|---|---|
| 26 | En `actividades-ciudadano.html` un enlace fuera del menú rompía la barra lateral. | M | Menús regenerados desde una única definición. |
| 27 | `sesion.js` reconstruía el menú ciudadano sin «Para mí». | M | Menús canónicos por rol en `sesion.js` y en cada página. |
| 28 | Menús administrativos distintos entre páginas y opción activa incorrecta. | M | Misma barra lateral en todas las páginas, agrupada en Gestión, Catálogos y Análisis. |
| 29 | El tema oscuro no cubría categorías, Centro de reportes ni recomendaciones. | B | Reglas de tema oscuro para esos módulos y los nuevos. |
| 30 | El inicio administrativo descargaba colecciones completas solo para contarlas. | M | `GET /api/analitica/resumen` con conteos en SQL Server. |
| 31 | `mascotas.html` no tenía el botón «Limpiar filtros» que el script esperaba. | B | Botón agregado. |
| 32 | En usuarios, la fotografía era un campo de texto editable. | M | Campo de solo lectura con opción para quitar la fotografía. |

### Reportes e innovación

| # | Hallazgo | Sev. | Corrección |
|---|---|---|---|
| 33 | La mayoría de los reportes eran agrupaciones simples. | M | Reportes con JOIN, conteos condicionales, `COUNT(DISTINCT)`, promedios con `DATEDIFF` y agrupación por dos columnas; cada tarjeta muestra su nivel, tablas y técnica. |
| 34 | La recomendación comparaba subcadenas exactas y su puntaje no se explicaba. | M | Reglas R1–R4 con puntos visibles, comparación normalizada y motivos por solicitud; nunca asigna ayudas. |

### Entrega

| # | Hallazgo | Sev. | Corrección |
|---|---|---|---|
| 35 | El paquete original incluía `bin/`, `obj/`, `.vs/`, `.mdf`/`.ldf`, archivos `.user` y fotografías de `uploads`. | M | El paquete de entrega los excluye (reglas de `.gitignore`). |
| 36 | `WeatherForecast.cs` era una plantilla sin uso. | B | Eliminado. |

### Hallazgos de la verificación final

| # | Hallazgo | Sev. | Corrección |
|---|---|---|---|
| 37 | En «Mi perfil», el selector de archivo oculto medía 1440 px por una regla más específica y provocaba desplazamiento horizontal. | B | Selector con especificidad suficiente. `perfil.css` |
| 38 | El texto del botón «Seleccionar fotografía» heredaba el color oscuro de las etiquetas (bajo contraste). | B | Texto blanco forzado en ese botón. `perfil.css` |
| 39 | Con cuatro acciones por actividad, la tabla excedía el ancho del panel. | B | Acciones en cuadrícula de 2 × 2 y cupos en dos líneas. `actividades.css/js` |
| 40 | Reactivar una inscripción cancelada desde administración no estaba en una transacción. | B | Conteo de cupos y cambio dentro de una transacción `Serializable`. `ActividadesController.cs` |

## Problemas no resueltos

| Problema | Explicación | Qué hacer |
|---|---|---|
| Compilación no verificada | El entorno de preparación no tenía .NET SDK. Se hicieron revisiones estáticas (estructura de 51 archivos C# y 278 referencias a constantes de dominio), pero solo el compilador confirma que no hay errores. | `dotnet build` o compilar en Visual Studio (`PRUEBAS.md`, P-01). |
| Scripts SQL no ejecutados | No había SQL Server disponible. | Ejecutar según `README_DATABASE.md` y revisar `Verificacion_ComunidadConecta_Integridad.sql`. |
| Pruebas de extremo a extremo pendientes | Sin servidor ni base, los flujos completos (API + SQL Server) no se pudieron ejecutar. La interfaz sí se probó con respuestas simuladas. | Lista de pruebas en `PRUEBAS.md`. |
| Mensajería | `MENSAJES` existe en el esquema, pero no hay módulo; no lo exige la rúbrica. | Se conserva la tabla sin cambios. |
| FK de departamentos condicionada a los datos | Si una base existente tiene departamentos que no coinciden con el catálogo, el script omite la FK (no inventa ni borra datos). | Corregir esos registros desde la aplicación y volver a ejecutar el script. |
| Archivos movidos | Si se copia la entrega encima de la carpeta antigua, quedan cuatro archivos que provocan clases duplicadas. | Borrarlos según `README.md`, sección «Obtener el proyecto sin perder datos». |
