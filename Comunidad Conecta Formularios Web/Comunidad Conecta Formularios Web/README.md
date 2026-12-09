# Comunidad Conecta

Plataforma web para que una institución local (por ejemplo, una alcaldía, una ADESCO o una organización comunitaria) coordine la ayuda entre vecinos: solicitudes y ofertas de ayuda, donaciones, reportes comunitarios, mascotas perdidas y actividades. Tiene dos experiencias separadas por rol:

- **Panel administrativo** (rol `Administrador`): gestiona catálogos, usuarios, vinculaciones de ayuda, entregas de donaciones, seguimiento de reportes, asistencia a actividades y el Centro de reportes.
- **Portal ciudadano** (rol `Ciudadano`): publica y da seguimiento a sus propias solicitudes, ofertas, donaciones, reportes y mascotas, se inscribe en actividades y recibe recomendaciones personalizadas.

> **Estado de esta entrega.** El código fue auditado y corregido, y se ejecutaron verificaciones estáticas y pruebas de interfaz en un navegador sin interfaz gráfica. En el entorno donde se preparó la entrega **no había .NET SDK ni SQL Server**, por lo que **no se compiló la solución ni se ejecutaron los scripts SQL**. Esas pruebas, con sus pasos exactos, están en [`PRUEBAS.md`](PRUEBAS.md) y deben realizarse antes de la demostración.

## Documentación

| Documento | Contenido |
|---|---|
| [`README_DATABASE.md`](README_DATABASE.md) | Scripts SQL, orden de ejecución, respaldo y verificación |
| [`ANALISIS_3FN.md`](ANALISIS_3FN.md) | Normalización (1FN, 2FN, 3FN), claves, restricciones y decisiones de diseño |
| [`AUDITORIA.md`](AUDITORIA.md) | Hallazgos de la auditoría, correcciones aplicadas y problemas no resueltos |
| [`PRUEBAS.md`](PRUEBAS.md) | Pruebas ejecutadas con resultados y pruebas pendientes con pasos locales |
| [`MATRIZ_RUBRICA.md`](MATRIZ_RUBRICA.md) | Matriz de verificación frente a la rúbrica con puntuación estimada |

## Funcionalidades

### Panel administrativo

| Módulo | Página | Qué permite |
|---|---|---|
| Inicio | `inicio.html` | Indicadores calculados en SQL Server (`/api/analitica/resumen`) |
| Solicitudes | `solicitudes.html` | CRUD con departamento obligatorio, ubicación opcional del mismo departamento, prioridad y estado controlado por las ayudas |
| Ofertas y ayudas | `ofrecer-ayuda.html` | CRUD de ofertas y vinculación solicitud–oferta (ayuda) con finalización y cancelación transaccionales |
| Donaciones | `donaciones.html` | Publicación, punto de entrega, asignación de beneficiario ciudadano, confirmación de entrega y liberación |
| Reportes comunitarios | `reportes.html` | Registro, edición y cambio de estado; fecha de resolución automática |
| Actividades | `actividades.html` | CRUD de actividades, ocupación de cupos, participantes y registro de asistencia |
| Mascotas | `mascotas.html` | CRUD de reportes de mascotas con fotografía validada |
| Categorías | `categorias.html` | CRUD con activación/desactivación y borrado protegido |
| Habilidades | `habilidades.html` | CRUD del catálogo y consulta de perfiles que tienen cada habilidad |
| Ubicaciones | `ubicaciones.html` | CRUD por departamento, coordenadas opcionales y bloqueo de borrado si está en uso |
| Usuarios | `usuarios.html` | Gestión de cuentas, rol y departamento del catálogo |
| Centro de reportes | `reportes-analiticos.html` | Diez reportes con filtro de fechas, CSV por reporte e impresión |
| Mi perfil | `perfil.html` | Datos personales, departamento, habilidades, fotografía y contraseña |

### Portal ciudadano

| Módulo | Página | Qué permite |
|---|---|---|
| Inicio | `inicio-ciudadano.html` | Accesos rápidos a cada módulo |
| Para mí | `oportunidades.html` | Recomendaciones explicadas por reglas (habilidades, departamento, historial y prioridad) |
| Solicitar ayuda | `solicitar-ayuda.html` | Publicar, editar, cancelar o eliminar solicitudes propias según su estado |
| Ofrecer ayuda | `ofrecer-ayuda-ciudadano.html` | Publicar ofertas propias; se puede llegar con la categoría precargada desde «Para mí» |
| Donaciones | `donaciones-ciudadano.html` | Publicar donaciones propias y consultar las recibidas y su punto de entrega |
| Reportar problema | `reportes-ciudadano.html` | Registrar reportes comunitarios y seguir su estado; editar o retirar mientras estén pendientes |
| Mascotas | `mascotas-ciudadano.html` | Reportar mascotas perdidas o encontradas con fotografía |
| Actividades | `actividades-ciudadano.html` | Inscribirse, cancelar y consultar la asistencia registrada |
| Mi perfil | `perfil.html` | Igual que en el panel administrativo |

## Tecnologías

- C# y ASP.NET Core sobre .NET 10 (controladores de API y páginas estáticas protegidas por rol).
- Entity Framework Core 10 con SQL Server (LocalDB en desarrollo). Se conservan los dos contextos existentes.
- HTML5, CSS3 y JavaScript sin frameworks.
- Autenticación por cookies, autorización por roles y BCrypt para las contraseñas.

## Estructura del proyecto

```text
Comunidad Conecta Formularios Web/
├── Controllers/        # API administrativa (/api/...) y ciudadana (/api/ciudadano/...)
├── Data/               # ComunidadConectaContext (legado) y ComunidadConectaScaffoldContext
├── Models/
│   ├── DTOs/           # Objetos de transferencia de datos
│   └── EntidadesBD/    # Entidades de SQL Server
├── Servicios/          # Reglas de dominio, seguridad de sesión, catálogos y validación
├── database/           # Scripts SQL de creación, actualización y verificación
├── wwwroot/
│   ├── Paginas/        # Páginas HTML (se sirven en /paginas/... según el rol)
│   ├── css/  js/       # Estilos y lógica del cliente
│   └── uploads/        # Fotografías cargadas (no se versionan)
├── Program.cs          # Autenticación, seguridad HTTP, límites de intentos y rutas de páginas
└── *.md                # Documentación
```

## Instalación y ejecución

### 1. Requisitos

1. Windows 10 u 11.
2. Visual Studio 2026 con la carga de trabajo **ASP.NET y desarrollo web** (incluye el SDK de .NET 10 y SQL Server LocalDB).
3. SQL Server Management Studio (SSMS) o `sqlcmd` para ejecutar los scripts.

### 2. Obtener el proyecto sin perder datos

1. Respalde su base de datos (`README_DATABASE.md`, sección «Respaldo»).
2. Extraiga esta entrega en una **carpeta nueva**. No borre ni mueva la carpeta anterior: la versión original guardaba `Data/bd_comunidadconecta.mdf` y `.ldf`, y si su base de LocalDB usa esos archivos, eliminarlos la dejaría inutilizable. La aplicación se conecta por nombre de base (`Database=bd_comunidadconecta`), así que la carpeta nueva no necesita esos archivos; por eso la entrega no los incluye.
3. Copie la carpeta `wwwroot/uploads` de la versión anterior a la nueva para conservar las fotografías ya cargadas (la entrega no incluye fotografías de usuarios).
4. Si prefiere copiar la entrega encima de la carpeta anterior (por ejemplo, en su repositorio Git), **elimine estos cuatro archivos**, que esta versión quitó o movió. Si quedan, la compilación falla por clases duplicadas:
   - `Controllers/WeatherForecastController.cs` (definía `DiagnosticoController`; ahora está en `Controllers/DiagnosticoController.cs`).
   - `WeatherForecast.cs` (plantilla sin uso).
   - `Data/DTOs/Categorias/CategoriaGuardarDto.cs` y `Data/DTOs/Categorias/CategoriaRespuestaDto.cs` (movidos a `Models/DTOs/Categorias/` con el mismo espacio de nombres).

### 3. Preparar la base de datos

- **Instalación nueva:** ejecute `database/ComunidadConecta_Schema.sql` y después `database/DatosIniciales_Categorias.sql`.
- **Base existente:** respalde y ejecute, en este orden, `Actualizacion_Solicitudes_Departamentos_Prioridad.sql`, `Actualizacion_ComunidadConecta_Rubrica.sql`, `Actualizacion_Donaciones_Entrega.sql`, `Actualizacion_ComunidadConecta_Integridad.sql` y `DatosIniciales_Categorias.sql`.
- Compruebe el resultado con `Verificacion_ComunidadConecta_Integridad.sql` (solo lectura).

Los detalles, comandos `sqlcmd` y qué hacer si un script informa datos que debe revisar están en [`README_DATABASE.md`](README_DATABASE.md).

### 4. Cadena de conexión

`appsettings.json` usa la instancia documentada del proyecto y no contiene contraseñas:

```json
"ComunidadConecta": "Server=(localdb)\\MSSQLLocalDB;Database=bd_comunidadconecta;Integrated Security=True;TrustServerCertificate=True;"
```

Si usa SQL Server Express, cambie solo el servidor en una copia local (por ejemplo `Server=localhost\\SQLEXPRESS`).

### 5. Compilar y ejecutar

En Visual Studio: abra `Comunidad Conecta Formularios Web.slnx`, seleccione el perfil **https**, compile con `Ctrl+Mayús+B` y ejecute con `F5`.

Con la consola, desde la carpeta del proyecto:

```powershell
dotnet build
dotnet run --launch-profile https
```

La aplicación queda en `https://localhost:7290`. Use siempre el perfil **https**: la cookie de sesión está marcada como `Secure`.

Compruebe la conexión con SQL Server abriendo `https://localhost:7290/api/diagnostico/base-datos` (debe responder `"conectado": true`). El archivo `Comunidad Conecta Formularios Web.http` contiene ejemplos de solicitudes.

### 6. Crear las cuentas de prueba

1. En `https://localhost:7290/` elija **Crear una cuenta** y registre dos cuentas con correos de prueba. Toda cuenta nueva recibe el rol `Ciudadano`.
2. Edite `database/PromoverUsuarioAdministrador.sql`, escriba el correo de la segunda cuenta y ejecútelo.
3. Inicie sesión con esa cuenta. Si ya tenía una sesión abierta, el servidor la invalida al detectar el cambio de rol y pedirá iniciar sesión de nuevo.
4. Use una ventana normal para el administrador y una privada para el ciudadano.

No se incluyen credenciales predefinidas.

## Guion de demostración (escenario institucional)

Escenario: la unidad de participación ciudadana de una alcaldía coordina ayuda entre vecinos de San Salvador y San Miguel.

1. **Administrador:** registra ubicaciones de referencia (casa comunal, parque) y revisa categorías y habilidades.
2. **Ciudadano A:** completa su perfil con departamento y habilidades; publica una solicitud y reporta un problema comunitario.
3. **Ciudadano B:** abre «Para mí», ve la solicitud recomendada con sus motivos y publica una oferta desde el enlace precargado.
4. **Administrador:** vincula la solicitud con la oferta (solo se listan ofertas de otra persona), finaliza la ayuda y comprueba que la solicitud queda `Resuelta`.
5. **Administrador:** asigna una donación a un ciudadano, define el punto de entrega y confirma la entrega; el ciudadano la ve en «Donaciones».
6. **Administrador:** cambia el reporte comunitario a `Resuelto` (se registra la fecha) y lo reabre (la fecha se limpia).
7. **Administrador:** crea una actividad, el ciudadano se inscribe y el administrador registra su asistencia.
8. **Centro de reportes:** filtra por fechas, exporta un CSV e imprime el resumen.
9. **Seguridad:** el ciudadano intenta abrir `/paginas/usuarios.html` y es redirigido a su inicio; una llamada a `/api/usuarios` con su sesión responde 403.

## Seguridad

- Contraseñas con BCrypt; un hash inválido en la base no provoca error 500.
- Cookie `HttpOnly`, `Secure` y `SameSite=Lax` con expiración deslizante de 2 horas. En cada solicitud a `/api` y `/paginas` el servidor comprueba que la cuenta exista y que su rol y contraseña no hayan cambiado; si cambiaron, cierra la sesión.
- Autorización por rol en todos los controladores (`Administrador` o `Ciudadano`) y en las páginas HTML, que se sirven desde una ruta protegida.
- Las operaciones ciudadanas obtienen el usuario desde la identidad autenticada; nunca de un `idUsuario` enviado por el navegador, y filtran por propietario.
- Validación en el servidor con mensajes en español; consultas mediante Entity Framework (parametrizadas).
- Límite de 10 intentos de inicio de sesión por minuto y de 20 registros por hora por dirección IP.
- Cabeceras de seguridad (CSP sin scripts en línea, `nosniff`, `frame-ancestors 'none'`) y verificación de origen en los métodos que modifican datos.
- Fotografías validadas por su firma binaria (JPG, PNG, WEBP), máximo 5 MB, con nombre aleatorio; no se aceptan URL externas como fotografía.

## Qué se versiona

Se versiona el código fuente, los scripts SQL y la documentación. No se versionan `bin/`, `obj/`, `.vs/`, archivos `.user` y `.suo`, `appsettings.Development.json`, bases locales (`.mdf`, `.ldf`, `.bak`, `.bacpac`) ni `wwwroot/uploads/`. Las reglas están en `.gitignore`.

## Limitaciones conocidas

- La compilación, la ejecución de los scripts SQL y las pruebas de extremo a extremo quedan pendientes de realizarse en Visual Studio y SQL Server (`PRUEBAS.md`).
- La tabla `MENSAJES` existe en el esquema, pero la aplicación no tiene un módulo de mensajería.
- Más detalles en la sección «Problemas no resueltos» de [`AUDITORIA.md`](AUDITORIA.md).
