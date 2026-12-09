using System.ComponentModel.DataAnnotations;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/solicitudes")]
    [Authorize(Roles = "Administrador")]
    public class SolicitudesController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        private static readonly string[] EstadosIniciales =
        {
            EstadosDominio.Solicitud.Pendiente,
            EstadosDominio.Solicitud.Activa
        };

        private static readonly string[] EstadosEditablesSinAyuda =
        {
            EstadosDominio.Solicitud.Pendiente,
            EstadosDominio.Solicitud.Activa,
            EstadosDominio.Solicitud.Resuelta,
            EstadosDominio.Solicitud.Cancelada
        };

        public SolicitudesController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        // GET: api/solicitudes
        [HttpGet]
        public async Task<IActionResult> ObtenerSolicitudes()
        {
            var solicitudes = await ConsultaRespuesta()
                .OrderByDescending(s => s.FechaPublicacion)
                .ThenByDescending(s => s.IdSolicitud)
                .ToListAsync();

            solicitudes.ForEach(CompletarRespuesta);

            return Ok(solicitudes);
        }

        // GET: api/solicitudes/catalogos
        [HttpGet("catalogos")]
        public async Task<IActionResult> ObtenerCatalogos()
        {
            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.Nombres)
                .ThenBy(u => u.Apellidos)
                .Select(u => new
                {
                    idUsuario = u.IdUsuario,
                    nombreCompleto = u.Nombres + " " + u.Apellidos,
                    correo = u.Correo
                })
                .ToListAsync();

            var categorias = await _context.Categorias
                .AsNoTracking()
                .Where(c => c.Estado == true)
                .OrderBy(c => c.Nombre)
                .Select(c => new
                {
                    idCategoria = c.IdCategoria,
                    nombre = c.Nombre
                })
                .ToListAsync();

            var departamentos = await _context.Departamentos
                .AsNoTracking()
                .OrderBy(d => d.Nombre)
                .Select(d => new
                {
                    idDepartamento = d.IdDepartamento,
                    nombre = d.Nombre
                })
                .ToListAsync();

            var ubicaciones = await _context.Ubicaciones
                .AsNoTracking()
                .OrderBy(u => u.Departamento)
                .ThenBy(u => u.Direccion)
                .Select(u => new
                {
                    idUbicacion = u.IdUbicacion,
                    direccion = u.Direccion,
                    departamento = u.Departamento,
                    nombre = u.Departamento == null
                        ? u.Direccion
                        : u.Direccion + ", " + u.Departamento
                })
                .ToListAsync();

            return Ok(new
            {
                usuarios,
                categorias,
                departamentos,
                ubicaciones,
                estados = EstadosDominio.Solicitud.Todos,
                prioridades = EstadosDominio.Prioridad.Todos
            });
        }

        // GET: api/solicitudes/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var solicitud = await ConsultaRespuesta()
                .FirstOrDefaultAsync(s => s.IdSolicitud == id);

            if (solicitud == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la solicitud."
                });
            }

            CompletarRespuesta(solicitud);

            return Ok(solicitud);
        }

        // POST: api/solicitudes
        [HttpPost]
        public async Task<IActionResult> CrearSolicitud([FromBody] SolicitudGuardarDto datos)
        {
            var validacion = await ValidarDatos(datos);

            if (validacion.Error != null)
                return BadRequest(new { mensaje = validacion.Error });

            var estado = EstadosDominio.Canonico(datos.Estado, EstadosIniciales);

            if (estado == null)
            {
                return BadRequest(new
                {
                    mensaje = "Una solicitud nueva solo puede registrarse como Pendiente o Activa. Los estados En proceso y Resuelta se asignan al gestionar las ayudas."
                });
            }

            var solicitud = new SolicitudesAyudum
            {
                IdUsuario = datos.IdUsuario,
                IdCategoria = datos.IdCategoria,
                IdDepartamento = datos.IdDepartamento,
                IdUbicacion = validacion.IdUbicacion,
                Titulo = datos.Titulo.Trim(),
                Descripcion = datos.Descripcion.Trim(),
                FechaPublicacion = datos.FechaPublicacion ?? DateTime.Now,
                Prioridad = validacion.Prioridad,
                Estado = estado
            };

            _context.SolicitudesAyuda.Add(solicitud);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo guardar la solicitud. Verifica las relaciones y los datos enviados."
                });
            }

            var respuesta = await ConsultaRespuesta()
                .FirstAsync(s => s.IdSolicitud == solicitud.IdSolicitud);

            CompletarRespuesta(respuesta);

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = solicitud.IdSolicitud },
                respuesta);
        }

        // PUT: api/solicitudes/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarSolicitud(int id, [FromBody] SolicitudGuardarDto datos)
        {
            var solicitud = await _context.SolicitudesAyuda
                .FirstOrDefaultAsync(s => s.IdSolicitud == id);

            if (solicitud == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la solicitud."
                });
            }

            var validacion = await ValidarDatos(datos);

            if (validacion.Error != null)
                return BadRequest(new { mensaje = validacion.Error });

            var estadosAyudas = await _context.Ayudas
                .Where(a => a.IdSolicitud == id)
                .Select(a => a.Estado)
                .ToListAsync();

            var tieneAyudaActiva = estadosAyudas.Any(e => EstadosDominio.Es(e, EstadosDominio.Ayuda.EnProceso));
            var tieneAyudaFinalizada = estadosAyudas.Any(e => EstadosDominio.Es(e, EstadosDominio.Ayuda.Finalizada));

            var estadoSolicitado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Solicitud.Todos);

            if (estadoSolicitado == null)
                return BadRequest(new { mensaje = "El estado seleccionado no es válido." });

            if (tieneAyudaActiva && estadoSolicitado != EstadosDominio.Solicitud.EnProceso)
            {
                return Conflict(new
                {
                    mensaje = "La solicitud tiene una ayuda en proceso. Finaliza o cancela la ayuda desde Ofrecer ayuda para cambiar su estado."
                });
            }

            if (!tieneAyudaActiva && tieneAyudaFinalizada && estadoSolicitado != EstadosDominio.Solicitud.Resuelta)
            {
                return Conflict(new
                {
                    mensaje = "La solicitud ya fue atendida mediante una ayuda finalizada y debe permanecer como Resuelta."
                });
            }

            if (!tieneAyudaActiva &&
                !tieneAyudaFinalizada &&
                !EstadosEditablesSinAyuda.Contains(estadoSolicitado))
            {
                return Conflict(new
                {
                    mensaje = "El estado En proceso se asigna automáticamente al vincular la solicitud con una oferta."
                });
            }

            solicitud.IdUsuario = datos.IdUsuario;
            solicitud.IdCategoria = datos.IdCategoria;
            solicitud.IdDepartamento = datos.IdDepartamento;
            solicitud.IdUbicacion = validacion.IdUbicacion;
            solicitud.Titulo = datos.Titulo.Trim();
            solicitud.Descripcion = datos.Descripcion.Trim();
            solicitud.FechaPublicacion = datos.FechaPublicacion ?? solicitud.FechaPublicacion;
            solicitud.Prioridad = validacion.Prioridad;
            solicitud.Estado = estadoSolicitado;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios."
                });
            }

            return Ok(new
            {
                mensaje = "Solicitud actualizada correctamente."
            });
        }

        // DELETE: api/solicitudes/1
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarSolicitud(int id)
        {
            var solicitud = await _context.SolicitudesAyuda
                .FirstOrDefaultAsync(s => s.IdSolicitud == id);

            if (solicitud == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la solicitud."
                });
            }

            var totalAyudas = await _context.Ayudas.CountAsync(a => a.IdSolicitud == id);

            if (totalAyudas > 0)
            {
                return Conflict(new
                {
                    mensaje = $"No se puede eliminar porque la solicitud tiene {totalAyudas} ayuda(s) registrada(s). Puedes marcarla como Cancelada para conservar el historial."
                });
            }

            _context.SolicitudesAyuda.Remove(solicitud);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se puede eliminar esta solicitud porque tiene registros relacionados."
                });
            }

            return Ok(new
            {
                mensaje = "Solicitud eliminada correctamente."
            });
        }

        private IQueryable<SolicitudRespuestaDto> ConsultaRespuesta()
        {
            return _context.SolicitudesAyuda
                .AsNoTracking()
                .Select(s => new SolicitudRespuestaDto
                {
                    IdSolicitud = s.IdSolicitud,
                    IdUsuario = s.IdUsuario,
                    IdCategoria = s.IdCategoria,
                    IdDepartamento = s.IdDepartamento,
                    IdUbicacion = s.IdUbicacion,
                    Titulo = s.Titulo,
                    Descripcion = s.Descripcion,
                    FechaPublicacion = s.FechaPublicacion,
                    Prioridad = s.Prioridad,
                    Estado = s.Estado,

                    Solicitante = s.IdUsuarioNavigation != null
                        ? s.IdUsuarioNavigation.Nombres + " " + s.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Categoria = s.IdCategoriaNavigation != null
                        ? s.IdCategoriaNavigation.Nombre
                        : "Sin categoría",

                    Departamento = s.IdDepartamentoNavigation != null
                        ? s.IdDepartamentoNavigation.Nombre
                        : s.IdUbicacionNavigation != null
                            ? s.IdUbicacionNavigation.Departamento
                            : null,

                    Direccion = s.IdUbicacionNavigation != null
                        ? s.IdUbicacionNavigation.Direccion
                        : null,

                    TotalAyudas = s.Ayuda.Count(),
                    TieneAyudaActiva = s.Ayuda.Any(a => a.Estado == EstadosDominio.Ayuda.EnProceso),
                    TieneAyudaFinalizada = s.Ayuda.Any(a => a.Estado == EstadosDominio.Ayuda.Finalizada)
                });
        }

        private static void CompletarRespuesta(SolicitudRespuestaDto solicitud)
        {
            solicitud.Estado = EstadosDominio.Mostrar(
                solicitud.Estado,
                EstadosDominio.Solicitud.Todos,
                EstadosDominio.Solicitud.Pendiente);

            solicitud.Prioridad = EstadosDominio.Mostrar(
                solicitud.Prioridad,
                EstadosDominio.Prioridad.Todos,
                EstadosDominio.Prioridad.Media);

            solicitud.Departamento ??= "Sin departamento";
            solicitud.Ubicacion = CatalogosServicio.DescribirUbicacion(
                solicitud.Direccion,
                solicitud.Departamento);
        }

        private async Task<ValidacionSolicitud> ValidarDatos(SolicitudGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo))
                return ValidacionSolicitud.ConError("El título es obligatorio.");

            if (datos.Titulo.Trim().Length > 100)
                return ValidacionSolicitud.ConError("El título no puede superar los 100 caracteres.");

            if (string.IsNullOrWhiteSpace(datos.Descripcion))
                return ValidacionSolicitud.ConError("La descripción es obligatoria.");

            if (datos.Descripcion.Trim().Length > 500)
                return ValidacionSolicitud.ConError("La descripción no puede superar los 500 caracteres.");

            if (datos.FechaPublicacion.HasValue && datos.FechaPublicacion.Value.Date > DateTime.Today)
                return ValidacionSolicitud.ConError("La fecha de publicación no puede ser posterior a hoy.");

            var prioridad = EstadosDominio.Canonico(datos.Prioridad, EstadosDominio.Prioridad.Todos);

            if (prioridad == null)
                return ValidacionSolicitud.ConError("La prioridad seleccionada no es válida.");

            if (datos.IdUsuario <= 0 ||
                !await _context.Usuarios.AnyAsync(u => u.IdUsuario == datos.IdUsuario))
            {
                return ValidacionSolicitud.ConError("Selecciona un usuario válido.");
            }

            if (datos.IdCategoria <= 0 ||
                !await _context.Categorias.AnyAsync(c => c.IdCategoria == datos.IdCategoria && c.Estado == true))
            {
                return ValidacionSolicitud.ConError("Selecciona una categoría activa.");
            }

            var departamento = datos.IdDepartamento > 0
                ? await _context.Departamentos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.IdDepartamento == datos.IdDepartamento)
                : null;

            if (departamento == null)
                return ValidacionSolicitud.ConError("Selecciona un departamento válido.");

            int? idUbicacion = datos.IdUbicacion is > 0 ? datos.IdUbicacion : null;

            if (idUbicacion.HasValue)
            {
                var ubicacion = await _context.Ubicaciones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.IdUbicacion == idUbicacion.Value);

                if (ubicacion == null)
                    return ValidacionSolicitud.ConError("Selecciona una ubicación válida.");

                if (!string.IsNullOrWhiteSpace(ubicacion.Departamento) &&
                    !EstadosDominio.Es(ubicacion.Departamento, departamento.Nombre))
                {
                    return ValidacionSolicitud.ConError(
                        $"La ubicación seleccionada pertenece a {ubicacion.Departamento}; elige una ubicación de {departamento.Nombre} o deja la ubicación vacía.");
                }
            }

            return new ValidacionSolicitud(null, prioridad, idUbicacion);
        }

        private sealed record ValidacionSolicitud(string? Error, string Prioridad, int? IdUbicacion)
        {
            public static ValidacionSolicitud ConError(string error) => new(error, string.Empty, null);
        }
    }

    public class SolicitudGuardarDto
    {
        public int IdUsuario { get; set; }

        public int IdCategoria { get; set; }

        public int IdDepartamento { get; set; }

        public int? IdUbicacion { get; set; }

        [Required(ErrorMessage = "El título es obligatorio.")]
        [StringLength(100, ErrorMessage = "El título no puede superar los 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        public DateTime? FechaPublicacion { get; set; }

        [Required(ErrorMessage = "Selecciona una prioridad.")]
        [StringLength(20)]
        public string Prioridad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecciona un estado.")]
        [StringLength(20)]
        public string Estado { get; set; } = string.Empty;
    }

    public class SolicitudRespuestaDto
    {
        public int IdSolicitud { get; set; }

        public int? IdUsuario { get; set; }

        public int? IdCategoria { get; set; }

        public int? IdDepartamento { get; set; }

        public int? IdUbicacion { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public DateTime? FechaPublicacion { get; set; }

        public string? Prioridad { get; set; }

        public string? Estado { get; set; }

        public string Solicitante { get; set; } = string.Empty;

        public string Categoria { get; set; } = string.Empty;

        public string? Departamento { get; set; }

        public string? Direccion { get; set; }

        public string Ubicacion { get; set; } = string.Empty;

        public int TotalAyudas { get; set; }

        public bool TieneAyudaActiva { get; set; }

        public bool TieneAyudaFinalizada { get; set; }
    }
}
