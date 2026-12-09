# Pruebas de Comunidad Conecta

## Resumen

| Grupo | Estado | Resultado |
|---|---|---|
| Verificaciones estáticas del código | Ejecutadas | Sin errores |
| Interfaz en navegador (Chromium sin interfaz, API simulada) | Ejecutadas | 35 visitas sin errores de JavaScript; 4 defectos visuales encontrados y corregidos |
| Compilación de la solución | **No ejecutada** | El entorno de preparación no tenía .NET SDK |
| Scripts SQL en SQL Server | **No ejecutados** | El entorno de preparación no tenía SQL Server |
| Pruebas de extremo a extremo (navegador + API + SQL Server) | **No ejecutadas** | Requieren las dos anteriores; pasos en la sección 2 |

Ningún resultado de esta lista se declara exitoso sin haberse ejecutado.

## 1. Pruebas ejecutadas

### 1.1 Verificaciones estáticas

| Prueba | Herramienta | Alcance | Resultado |
|---|---|---|---|
| Sintaxis de JavaScript | `node --check` (Node 22) | 24 archivos de `wwwroot/js` | 24 correctos |
| Errores de JavaScript | ESLint 10 con reglas de corrección (`no-undef`, `no-redeclare`, `no-unreachable`, `no-dupe-keys`, etc.) | 24 archivos | 0 errores, 0 avisos |
| Identificadores globales repetidos entre los scripts de una misma página | Análisis con el compilador de TypeScript | 23 páginas | 0 conflictos |
| Elementos buscados por los scripts (`getElementById`, `$()`) frente a los `id` de cada página | Script de comparación | 23 páginas | 0 referencias rotas |
| Estructura de C# (llaves, paréntesis y cadenas balanceados) | Analizador propio | 51 archivos `.cs` | 0 problemas |
| Constantes de estado usadas en C# | Comparación con `Servicios/ReglasDominio.cs` | 278 referencias | 0 inexistentes |
| Estructura de los scripts SQL (lotes, bloques y transacciones) | Analizador propio | 11 scripts | 11 correctos |
| Nombres de índices, FK y CHECK creados por las actualizaciones frente al esquema completo | Comparación de nombres | 4 scripts de actualización | Coinciden (incluidas las 16 restricciones CHECK) |
| Codificación y fin de línea | Script de revisión | Archivos de texto del proyecto | UTF-8 válido, sin mezcla de fines de línea; `.sql` con BOM |

Estas verificaciones no sustituyen al compilador de C# ni a la ejecución en SQL Server.

### 1.2 Interfaz en navegador con la API simulada

**Método.** Se sirvió `wwwroot` sin cambios y se abrió cada página en Chromium sin interfaz (Playwright 1.63). Las respuestas de `/api/...` se simularon con datos de prueba que siguen la forma de los DTO de los controladores. El objetivo fue detectar errores de JavaScript, incompatibilidades entre el contrato de la API y la interfaz, y problemas de diseño. **No prueba el servidor ni la base de datos.**

| Caso | Resultado |
|---|---|
| 13 páginas administrativas a 1440 × 900 | Sin errores de JavaScript; barra lateral con 13 opciones |
| 9 páginas ciudadanas a 1440 × 900 | Sin errores de JavaScript; barra lateral con 9 opciones |
| Nueva solicitud: elegir «San Salvador» | La ubicación muestra «Sin ubicación específica» y solo las 2 ubicaciones de ese departamento; estados habilitados: Pendiente y Activa |
| Editar una solicitud con ayuda en proceso | Estado bloqueado en «En proceso», mensaje explicativo y botón eliminar deshabilitado |
| Vincular ayuda | Solo aparece la oferta de otra persona, en el grupo «Misma categoría (Educación)»; la oferta del propio solicitante no se lista |
| Participantes de una actividad | 2 filas y resumen «1 de 20 cupos ocupados · 0 asistencia(s) · 1 cancelación(es)» |
| Centro de reportes | 10 tarjetas (3 básicas, 4 intermedias, 3 avanzadas); el reporte sin datos muestra «No hay registros para el período seleccionado.»; el CSV descargado tiene BOM, encabezados en español y los valores esperados |
| Nuevo reporte ciudadano | Departamento del perfil preseleccionado; «Retirar» deshabilitado en un reporte resuelto |
| Mis solicitudes (ciudadano) | «Cancelar» habilitado en una solicitud pendiente; «Editar» deshabilitado en una solicitud en proceso |
| Tema oscuro | Centro de reportes, Habilidades, Solicitudes y Para mí sin errores y con contraste correcto |
| Pantalla móvil 390 × 844 | Inicio ciudadano y Reportar problema sin errores; menú en dos columnas |
| Desbordamiento horizontal | 21 páginas a 1440 px y a 390 px sin desbordamiento |

**Defectos encontrados y corregidos durante estas pruebas:** desplazamiento horizontal en «Mi perfil», texto de bajo contraste en «Seleccionar fotografía», tabla de actividades más ancha que su panel y botón «Exportar CSV» que sobresalía de algunas tarjetas del Centro de reportes. También se corrigieron textos en singular («1 registro», «1 recomendación»).

## 2. Pruebas pendientes (ejecutar localmente)

### Preparación

1. Respalde la base y aplique los scripts según `README_DATABASE.md`.
2. Ejecute `Verificacion_ComunidadConecta_Integridad.sql` y anote cualquier observación.
3. Ejecute la aplicación con el perfil **https** (`https://localhost:7290`).
4. Registre tres cuentas: **Admin** (promovida con `PromoverUsuarioAdministrador.sql`), **Ciudadano A** y **Ciudadano B**. Use una ventana normal y otra privada.
5. Para comprobar datos en SQL Server use SSMS sobre `bd_comunidadconecta`.

Anote el resultado de cada prueba en la última columna.

### Compilación y base de datos

| ID | Prueba | Pasos | Resultado esperado | Resultado obtenido |
|---|---|---|---|---|
| P-01 | Compilación | `dotnet build` en la carpeta del proyecto (o Compilar solución en Visual Studio) | 0 errores | |
| P-02 | Scripts SQL | Ejecutar los scripts en el orden de `README_DATABASE.md` | Sin errores; los resultados de la actualización 4 indican «Creada» o «Ya existía» | |
| P-03 | Conexión | Abrir `https://localhost:7290/api/diagnostico/base-datos` | `"conectado": true` | |

### Autenticación, roles y seguridad

| ID | Prueba | Pasos | Resultado esperado | Resultado obtenido |
|---|---|---|---|---|
| P-04 | Registro de ciudadanos | Crear una cuenta con departamento; repetir con el mismo correo | Cuenta con rol `Ciudadano` y acceso a `inicio-ciudadano.html`; el correo repetido se rechaza con un mensaje | |
| P-05 | Inicio y cierre de sesión | Entrar con contraseña correcta e incorrecta; cerrar sesión | Acceso o mensaje de error; tras cerrar sesión, `/paginas/inicio-ciudadano.html` redirige a `/?sesion=requerida` | |
| P-06 | Límite de intentos | 11 inicios de sesión fallidos en menos de un minuto | El intento 11 responde 429 con un mensaje en español | |
| P-07 | Acceso administrativo | Iniciar sesión como Admin | Abre `inicio.html` con el menú administrativo | |
| P-08 | Ciudadano en páginas y API de administración | Como ciudadano abrir `/paginas/usuarios.html`; en la consola del navegador ejecutar `fetch('/api/usuarios').then(r => r.status)` | Redirección a su inicio con aviso de acceso denegado; estado 403 | |
| P-09 | Administrador en API ciudadana | Como Admin ejecutar `fetch('/api/ciudadano/coincidencias').then(r => r.status)` | 403 | |
| P-10 | Sin sesión | En una ventana privada sin iniciar sesión, abrir `/paginas/inicio.html` y llamar a `/api/solicitudes` | Redirección a `/?sesion=requerida`; 401 | |
| P-11 | Registros de otra persona | Como Ciudadano B, `fetch('/api/ciudadano/solicitudes/ID_DE_A', {method:'DELETE'}).then(r => r.status)` con una solicitud de A | 404; la solicitud de A no cambia | |
| P-12 | Sesión invalidada | Con el Ciudadano A conectado, cambiar su rol en Usuarios (o su contraseña) y recargar | La sesión se cierra y pide iniciar sesión de nuevo | |

### Formularios básicos (CRUD)

| ID | Módulo | Pasos | Resultado esperado | Resultado obtenido |
|---|---|---|---|---|
| P-13 | Usuarios | Buscar, editar nombre, departamento y rol; intentar dejar campos vacíos; eliminar una cuenta sin registros | Cambios guardados; validaciones con mensaje; borrado protegido si la cuenta tiene registros | |
| P-14 | Categorías | Crear, buscar, editar, desactivar y eliminar; crear un nombre repetido | CRUD correcto; nombre repetido rechazado; no se elimina una categoría en uso | |
| P-15 | Habilidades | Crear, editar, ver perfiles y eliminar; eliminar una habilidad en uso | CRUD correcto; «Eliminar» deshabilitado si algún perfil la tiene | |
| P-16 | Ubicaciones | Crear con y sin coordenadas, con una sola coordenada, editar, filtrar y eliminar | Validación de coordenadas; borrado bloqueado si está en uso | |
| P-17 | Mascotas | Crear con fotografía JPG/PNG/WEBP, intentar un archivo de texto renombrado y uno mayor de 5 MB, editar y eliminar | Fotografía guardada en `/uploads/mascotas`; archivos inválidos rechazados | |

### Formularios intermedios

| ID | Formulario | Pasos | Resultado esperado | Resultado obtenido |
|---|---|---|---|---|
| P-18 | Perfil y habilidades (USUARIOS, USUARIO_HABILIDADES, HABILIDADES) | Como Ciudadano B elegir departamento y dos habilidades y guardar; quitar una y guardar | `SELECT * FROM USUARIO_HABILIDADES WHERE id_usuario = <B>` muestra exactamente las habilidades elegidas | |
| P-19 | Participación en actividades (ACTIVIDADES, PARTICIPANTES_ACTIVIDAD, USUARIOS) | Admin crea una actividad con 1 cupo; A se inscribe; B intenta inscribirse; A cancela; B se inscribe; Admin intenta registrar asistencia antes de la fecha | Inscripción de A; B rechazado por cupo; tras la cancelación B entra; asistencia anticipada rechazada | |
| P-20 | Gestión de actividades (ACTIVIDADES, USUARIOS, UBICACIONES) | Crear con organizador y ubicación, editar fecha y cupos, intentar eliminar una actividad con inscripciones | Cambios guardados; eliminación rechazada con sugerencia de marcarla Cancelada | |

### Formularios avanzados

| ID | Flujo | Pasos | Resultado esperado | Resultado obtenido |
|---|---|---|---|---|
| P-21 | Solicitudes, ofertas y ayudas | A publica una solicitud; B publica una oferta; Admin vincula ambas; Admin finaliza la ayuda | Al vincular: ayuda, solicitud y oferta `En proceso`; al finalizar: ayuda `Finalizada`, solicitud `Resuelta`, oferta `Finalizada` | |
| P-22 | Cancelar una ayuda | Vincular otra solicitud y oferta y cancelar la ayuda | Ayuda `Cancelada`; solicitud `Activa`; oferta `Disponible` | |
| P-23 | Reglas de ayudas | Intentar vincular una oferta del mismo solicitante; intentar editar la solicitud en proceso como A | Ambas operaciones rechazadas con mensaje | |
| P-24 | Donaciones | B publica una donación; Admin define el punto de entrega y la asigna a A; intenta asignarla al propio donante; confirma la entrega | `En proceso` con `fecha_reserva`; asignación al donante rechazada; `Entregada` con `fecha_entrega`; A la ve en «Donaciones asignadas a mí» con el punto de entrega | |
| P-25 | Liberar donación | Asignar otra donación y liberarla | Vuelve a `Disponible` y se limpian beneficiario y fechas | |
| P-26 | Reportes comunitarios | A crea un reporte; Admin lo pasa a `Resuelto`; luego a `En seguimiento`; A intenta editarlo | `fecha_resolucion` se registra y luego queda en NULL; A no puede editarlo porque ya no está pendiente | |

### Reportes, innovación y validaciones

| ID | Prueba | Pasos | Resultado esperado | Resultado obtenido |
|---|---|---|---|---|
| P-27 | Diez reportes | Abrir el Centro de reportes con los últimos 12 meses | Las 10 tarjetas cargan sin error | |
| P-28 | Contraste con SQL | Comparar el reporte 1 con `SELECT rol, COUNT(*) FROM USUARIOS GROUP BY rol` y el 2 con `SELECT estado, COUNT(*) FROM SOLICITUDES_AYUDA GROUP BY estado` (mismo período) | Totales iguales | |
| P-29 | Período sin datos | Filtrar un rango antiguo sin registros | Cada tarjeta muestra «No hay registros para el período seleccionado.» | |
| P-30 | Fechas inválidas | Poner «Desde» posterior a «Hasta» | Mensaje de validación y no se consulta | |
| P-31 | CSV e impresión | Exportar un reporte y abrirlo en Excel; usar «Imprimir resumen» | CSV con tildes correctas; vista de impresión en dos columnas | |
| P-32 | Recomendaciones | B registra la habilidad «Primeros auxilios» y el departamento San Salvador; A publica en San Salvador la solicitud «Curso de primeros auxilios para vecinos» con prioridad Alta | En «Para mí» de B, la solicitud aparece con los motivos R1, R2 y R4 y su puntuación; las solicitudes del propio B no aparecen; no se crea ninguna ayuda automáticamente | |
| P-33 | Recomendaciones sin perfil | Ciudadano sin habilidades ni departamento | Se muestran sugerencias generales marcadas como tales | |
| P-34 | Validaciones de campos | Enviar formularios vacíos, textos demasiado largos y una fecha de publicación futura | Mensajes en español en el formulario; nada se guarda | |
| P-35 | Registros inexistentes | `fetch('/api/solicitudes/999999').then(r => r.json())` como Admin | 404 con `mensaje` en español | |

## 3. Cómo reportar un fallo

Anote la prueba, los pasos, el mensaje mostrado y, si aplica, la respuesta de la API en la pestaña **Red** del navegador. Los errores del servidor se registran en la consola de Visual Studio sin mostrarse al usuario.
