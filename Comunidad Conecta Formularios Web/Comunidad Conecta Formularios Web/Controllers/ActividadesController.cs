using System.ComponentModel.DataAnnotations;
using System.Data;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/actividades")]
    [Authorize(Roles = "Administrador")]
    public class ActividadesController : ControllerBase
    {
        private const string Inscrito = EstadosDominio.Participacion.Inscrito;
        private const string Asistio = EstadosDominio.Participacion.Asistio;
        private const string Cancelado = EstadosDominio.Participacion.Cancelado;

        private readonly ComunidadConectaScaffoldContext _context;

        public ActividadesController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        // GET: api/actividades
        [HttpGet]
        public async Task<IActionResult> ObtenerActividades()
        {
            var actividades = await _context.Actividades
                .AsNoTracking()
                .OrderByDescending(a => a.Fecha)
                .ThenBy(a => a.Hora)
                .Select(a => new ActividadRespuestaDto
                {
                    IdActividad = a.IdActividad,
                    IdUsuario = a.IdUsuario,
                    IdUbicacion = a.IdUbicacion,
                    Titulo = a.Titulo,
                    Descripcion = a.Descripcion,
                    Fecha = a.Fecha,
                    Hora = a.Hora,
                    Cupos = a.Cupos,
                    Estado = a.Estado ?? EstadosDominio.Actividad.Programada,

                    Organizador = a.IdUsuarioNavigation != null
                        ? a.IdUsuarioNavigation.Nombres + " " + a.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Ubicacion = a.IdUbicacionNavigation != null
                        ? a.IdUbicacionNavigation.Direccion + ", " + (a.IdUbicacionNavigation.Departamento ?? "")
                        : "Ubicación no disponible",

                    ParticipantesRegistrados = a.ParticipantesActividads.Count(p =>
                        p.Estado == null || p.Estado == Inscrito || p.Estado == Asistio),

                    Asistencias = a.ParticipantesActividads.Count(p => p.Estado == Asistio)
                })
                .ToListAsync();

            actividades.ForEach(CompletarRespuesta);

            return Ok(actividades);
        }

        // GET: api/actividades/catalogos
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

            var ubicaciones = await _context.Ubicaciones
                .AsNoTracking()
                .OrderBy(u => u.Departamento)
                .ThenBy(u => u.Direccion)
                .Select(u => new
                {
                    idUbicacion = u.IdUbicacion,
                    nombre = u.Departamento == null
                        ? u.Direccion
                        : u.Direccion + ", " + u.Departamento
                })
                .ToListAsync();

            return Ok(new
            {
                usuarios,
                ubicaciones
            });
        }

        // GET: api/actividades/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var actividad = await _context.Actividades
                .AsNoTracking()
                .Include(a => a.IdUsuarioNavigation)
                .Include(a => a.IdUbicacionNavigation)
                .FirstOrDefaultAsync(a => a.IdActividad == id);

            if (actividad == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la actividad."
                });
            }

            var participantes = await ContarParticipantesActivos(id);

            return Ok(MapearRespuesta(actividad, participantes));
        }

        // GET: api/actividades/1/participantes
        [HttpGet("{id:int}/participantes")]
        public async Task<IActionResult> ObtenerParticipantes(int id)
        {
            var actividad = await _context.Actividades
                .AsNoTracking()
                .Where(a => a.IdActividad == id)
                .Select(a => new { a.IdActividad, a.Titulo, a.Fecha, a.Cupos, a.Estado })
                .FirstOrDefaultAsync();

            if (actividad == null)
                return NotFound(new { mensaje = "No se encontró la actividad." });

            var participantes = await _context.ParticipantesActividads
                .AsNoTracking()
                .Where(p => p.IdActividad == id)
                .OrderBy(p => p.FechaRegistro)
                .Select(p => new ParticipanteActividadDto
                {
                    IdParticipacion = p.IdParticipacion,
                    IdUsuario = p.IdUsuario,
                    NombreCompleto = p.IdUsuarioNavigation != null
                        ? p.IdUsuarioNavigation.Nombres + " " + p.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",
                    Correo = p.IdUsuarioNavigation != null ? p.IdUsuarioNavigation.Correo : null,
                    Departamento = p.IdUsuarioNavigation != null ? p.IdUsuarioNavigation.Departamento : null,
                    FechaRegistro = p.FechaRegistro,
                    Estado = p.Estado ?? Inscrito
                })
                .ToListAsync();

            participantes.ForEach(p => p.Estado = EstadosDominio.Mostrar(
                p.Estado,
                EstadosDominio.Participacion.Todos,
                Inscrito));

            return Ok(new
            {
                actividad = new
                {
                    idActividad = actividad.IdActividad,
                    titulo = actividad.Titulo,
                    fecha = actividad.Fecha,
                    cupos = actividad.Cupos,
                    estado = EstadosDominio.Mostrar(actividad.Estado, EstadosDominio.Actividad.Todos, EstadosDominio.Actividad.Programada)
                },
                participantes
            });
        }

        // PUT: api/actividades/1/participantes/5
        [HttpPut("{id:int}/participantes/{idParticipacion:int}")]
        public async Task<IActionResult> ActualizarParticipacion(
            int id,
            int idParticipacion,
            [FromBody] ParticipacionEstadoDto datos)
        {
            var nuevoEstado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Participacion.Todos);

            if (nuevoEstado == null)
                return BadRequest(new { mensaje = "Selecciona un estado de participación válido." });

            var actividad = await _context.Actividades
                .FirstOrDefaultAsync(a => a.IdActividad == id);

            if (actividad == null)
                return NotFound(new { mensaje = "No se encontró la actividad." });

            var participacion = await _context.ParticipantesActividads
                .FirstOrDefaultAsync(p => p.IdParticipacion == idParticipacion && p.IdActividad == id);

            if (participacion == null)
                return NotFound(new { mensaje = "No se encontró la inscripción en esta actividad." });

            var estadoActual = EstadosDominio.Mostrar(participacion.Estado, EstadosDominio.Participacion.Todos, Inscrito);

            if (estadoActual == nuevoEstado)
                return Ok(new { mensaje = "La participación ya tenía ese estado." });

            if (nuevoEstado == Asistio && actividad.Fecha > DateOnly.FromDateTime(DateTime.Today))
            {
                return Conflict(new
                {
                    mensaje = "La asistencia solo puede registrarse el día de la actividad o después."
                });
            }

            // Igual que en la inscripción ciudadana: el conteo de cupos y el cambio
            // se hacen en una transacción serializable para no exceder el cupo.
            await using var transaccion = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            if (estadoActual == Cancelado && nuevoEstado != Cancelado)
            {
                var ocupados = await ContarParticipantesActivos(id);

                if (ocupados >= actividad.Cupos)
                    return Conflict(new { mensaje = "La actividad no tiene cupos disponibles para reactivar la inscripción." });
            }

            participacion.Estado = nuevoEstado;

            try
            {
                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo actualizar la participación." });
            }

            return Ok(new { mensaje = $"Participación actualizada a {nuevoEstado}." });
        }

        // POST: api/actividades
        [HttpPost]
        public async Task<IActionResult> CrearActividad([FromBody] ActividadGuardarDto datos)
        {
            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            var actividad = new Actividade
            {
                IdUsuario = datos.IdUsuario,
                IdUbicacion = datos.IdUbicacion,
                Titulo = datos.Titulo.Trim(),
                Descripcion = datos.Descripcion.Trim(),
                Fecha = datos.Fecha!.Value,
                Hora = datos.Hora!.Value,
                Cupos = datos.Cupos,
                Estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Actividad.Todos)
            };

            _context.Actividades.Add(actividad);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo guardar la actividad. Verifica sus datos y relaciones."
                });
            }

            await _context.Entry(actividad).Reference(a => a.IdUsuarioNavigation).LoadAsync();
            await _context.Entry(actividad).Reference(a => a.IdUbicacionNavigation).LoadAsync();

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = actividad.IdActividad },
                MapearRespuesta(actividad, 0));
        }

        // PUT: api/actividades/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarActividad(int id, [FromBody] ActividadGuardarDto datos)
        {
            var actividad = await _context.Actividades
                .FirstOrDefaultAsync(a => a.IdActividad == id);

            if (actividad == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la actividad."
                });
            }

            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            var participantes = await ContarParticipantesActivos(id);

            if (datos.Cupos < participantes)
            {
                return BadRequest(new
                {
                    mensaje = $"No puedes establecer menos de {participantes} cupos porque ya existen {participantes} participantes registrados."
                });
            }

            actividad.IdUsuario = datos.IdUsuario;
            actividad.IdUbicacion = datos.IdUbicacion;
            actividad.Titulo = datos.Titulo.Trim();
            actividad.Descripcion = datos.Descripcion.Trim();
            actividad.Fecha = datos.Fecha!.Value;
            actividad.Hora = datos.Hora!.Value;
            actividad.Cupos = datos.Cupos;
            actividad.Estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Actividad.Todos);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios de la actividad."
                });
            }

            return Ok(new
            {
                mensaje = "Actividad actualizada correctamente.",
                participantesRegistrados = participantes,
                cuposDisponibles = actividad.Cupos - participantes
            });
        }

        // DELETE: api/actividades/1
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarActividad(int id)
        {
            var actividad = await _context.Actividades
                .FirstOrDefaultAsync(a => a.IdActividad == id);

            if (actividad == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la actividad."
                });
            }

            var participantes = await _context.ParticipantesActividads
                .CountAsync(p => p.IdActividad == id);

            if (participantes > 0)
            {
                return Conflict(new
                {
                    mensaje = $"No se puede eliminar esta actividad porque tiene {participantes} inscripción(es) en su historial. Puedes marcarla como Cancelada."
                });
            }

            _context.Actividades.Remove(actividad);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se puede eliminar la actividad porque tiene registros relacionados."
                });
            }

            return Ok(new
            {
                mensaje = "Actividad eliminada correctamente."
            });
        }

        private Task<int> ContarParticipantesActivos(int idActividad)
        {
            return _context.ParticipantesActividads.CountAsync(p =>
                p.IdActividad == idActividad &&
                (p.Estado == null || p.Estado == Inscrito || p.Estado == Asistio));
        }

        private async Task<string?> ValidarDatos(ActividadGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo))
                return "El título de la actividad es obligatorio.";

            if (datos.Titulo.Trim().Length > 100)
                return "El título no puede superar los 100 caracteres.";

            if (string.IsNullOrWhiteSpace(datos.Descripcion))
                return "La descripción es obligatoria.";

            if (datos.Descripcion.Trim().Length > 500)
                return "La descripción no puede superar los 500 caracteres.";

            if (datos.IdUsuario == null ||
                !await _context.Usuarios.AnyAsync(u => u.IdUsuario == datos.IdUsuario))
            {
                return "Selecciona un organizador válido.";
            }

            if (datos.IdUbicacion == null ||
                !await _context.Ubicaciones.AnyAsync(u => u.IdUbicacion == datos.IdUbicacion))
            {
                return "Selecciona una ubicación válida. Si no existe, regístrala primero en Ubicaciones.";
            }

            if (datos.Fecha == null)
                return "La fecha de la actividad es obligatoria.";

            if (datos.Hora == null)
                return "La hora de la actividad es obligatoria.";

            if (datos.Cupos <= 0)
                return "Los cupos deben ser mayores que cero.";

            var estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Actividad.Todos);

            if (estado == null)
                return "El estado seleccionado no es válido.";

            if (estado == EstadosDominio.Actividad.Programada &&
                datos.Fecha.Value < DateOnly.FromDateTime(DateTime.Today))
            {
                return "Una actividad programada no puede tener una fecha pasada. Cambia la fecha o márcala como Finalizada.";
            }

            return null;
        }

        private static void CompletarRespuesta(ActividadRespuestaDto actividad)
        {
            actividad.Estado = EstadosDominio.Mostrar(
                actividad.Estado,
                EstadosDominio.Actividad.Todos,
                EstadosDominio.Actividad.Programada);

            actividad.CuposDisponibles = Math.Max(0, actividad.Cupos - actividad.ParticipantesRegistrados);
        }

        private static ActividadRespuestaDto MapearRespuesta(Actividade a, int participantes)
        {
            var respuesta = new ActividadRespuestaDto
            {
                IdActividad = a.IdActividad,
                IdUsuario = a.IdUsuario,
                IdUbicacion = a.IdUbicacion,
                Titulo = a.Titulo,
                Descripcion = a.Descripcion,
                Fecha = a.Fecha,
                Hora = a.Hora,
                Cupos = a.Cupos,
                Estado = a.Estado ?? EstadosDominio.Actividad.Programada,

                Organizador = a.IdUsuarioNavigation != null
                    ? a.IdUsuarioNavigation.Nombres + " " + a.IdUsuarioNavigation.Apellidos
                    : "Usuario no disponible",

                Ubicacion = a.IdUbicacionNavigation != null
                    ? a.IdUbicacionNavigation.Direccion + ", " + (a.IdUbicacionNavigation.Departamento ?? "")
                    : "Ubicación no disponible",

                ParticipantesRegistrados = participantes
            };

            CompletarRespuesta(respuesta);

            return respuesta;
        }
    }

    public class ActividadGuardarDto
    {
        [Required(ErrorMessage = "Selecciona un organizador.")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un organizador.")]
        public int? IdUsuario { get; set; }

        [Required(ErrorMessage = "Selecciona una ubicación.")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una ubicación.")]
        public int? IdUbicacion { get; set; }

        [Required(ErrorMessage = "El título de la actividad es obligatorio.")]
        [StringLength(100, ErrorMessage = "El título no puede superar los 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La fecha de la actividad es obligatoria.")]
        public DateOnly? Fecha { get; set; }

        [Required(ErrorMessage = "La hora de la actividad es obligatoria.")]
        public TimeOnly? Hora { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Los cupos deben ser mayores que cero.")]
        public int Cupos { get; set; }

        [Required(ErrorMessage = "Selecciona un estado.")]
        [StringLength(20)]
        public string Estado { get; set; } = string.Empty;
    }

    public class ActividadRespuestaDto
    {
        public int IdActividad { get; set; }

        public int? IdUsuario { get; set; }

        public int? IdUbicacion { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public DateOnly Fecha { get; set; }

        public TimeOnly Hora { get; set; }

        public int Cupos { get; set; }

        public string Estado { get; set; } = string.Empty;

        public string Organizador { get; set; } = string.Empty;

        public string Ubicacion { get; set; } = string.Empty;

        public int ParticipantesRegistrados { get; set; }

        public int Asistencias { get; set; }

        public int CuposDisponibles { get; set; }
    }

    public class ParticipanteActividadDto
    {
        public int IdParticipacion { get; set; }

        public int? IdUsuario { get; set; }

        public string NombreCompleto { get; set; } = string.Empty;

        public string? Correo { get; set; }

        public string? Departamento { get; set; }

        public DateTime? FechaRegistro { get; set; }

        public string Estado { get; set; } = string.Empty;
    }

    public class ParticipacionEstadoDto
    {
        [Required(ErrorMessage = "Selecciona un estado.")]
        [StringLength(20)]
        public string Estado { get; set; } = string.Empty;
    }
}
