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
    [Route("api/ciudadano/solicitudes")]
    [Authorize(Roles = "Ciudadano")]
    public class CiudadanoSolicitudesController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        public CiudadanoSolicitudesController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerMisSolicitudes()
        {
            var idUsuario = User.ObtenerIdUsuario();

            if (idUsuario == null)
                return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

            var departamentos = await _context.Departamentos
                .AsNoTracking()
                .ToListAsync();

            var registros = await _context.SolicitudesAyuda
                .AsNoTracking()
                .Where(s => s.IdUsuario == idUsuario.Value)
                .OrderByDescending(s => s.FechaPublicacion)
                .Select(s => new
                {
                    s.IdSolicitud,
                    s.IdCategoria,
                    s.IdDepartamento,
                    s.Titulo,
                    s.Descripcion,
                    s.FechaPublicacion,
                    s.Prioridad,
                    s.Estado,
                    Categoria = s.IdCategoriaNavigation != null ? s.IdCategoriaNavigation.Nombre : null,
                    Departamento = s.IdDepartamentoNavigation != null ? s.IdDepartamentoNavigation.Nombre : null,
                    DepartamentoUbicacion = s.IdUbicacionNavigation != null ? s.IdUbicacionNavigation.Departamento : null,
                    TotalAyudas = s.Ayuda.Count(),
                    AyudaActiva = s.Ayuda.Any(a => a.Estado == EstadosDominio.Ayuda.EnProceso)
                })
                .ToListAsync();

            var solicitudes = registros.Select(s =>
            {
                var nombreDepartamento = s.Departamento ?? s.DepartamentoUbicacion;
                var departamentoLegacy = departamentos.FirstOrDefault(d =>
                    TextoNormalizado.Normalizar(d.Nombre) == TextoNormalizado.Normalizar(nombreDepartamento));

                var estado = EstadosDominio.Mostrar(s.Estado, EstadosDominio.Solicitud.Todos, EstadosDominio.Solicitud.Pendiente);

                return new SolicitudCiudadanaRespuestaDto
                {
                    IdSolicitud = s.IdSolicitud,
                    IdCategoria = s.IdCategoria,
                    IdDepartamento = s.IdDepartamento ?? departamentoLegacy?.IdDepartamento,
                    Titulo = s.Titulo,
                    Descripcion = s.Descripcion,
                    FechaPublicacion = s.FechaPublicacion,
                    Prioridad = EstadosDominio.Mostrar(s.Prioridad, EstadosDominio.Prioridad.Todos, EstadosDominio.Prioridad.Media),
                    Estado = estado,
                    Categoria = s.Categoria ?? "Sin categoría",
                    Departamento = nombreDepartamento ?? "Sin departamento",
                    PuedeEditar = EsEditable(estado) && !s.AyudaActiva,
                    PuedeCancelar = EsEditable(estado) && !s.AyudaActiva,
                    PuedeEliminar = s.TotalAyudas == 0 && estado != EstadosDominio.Solicitud.EnProceso
                };
            }).ToList();

            return Ok(solicitudes);
        }

        [HttpGet("catalogos")]
        public async Task<IActionResult> ObtenerCatalogos()
        {
            var categorias = await _context.Categorias
                .AsNoTracking()
                .Where(c => c.Estado == true)
                .OrderBy(c => c.Nombre)
                .Select(c => new CategoriaSolicitudDto
                {
                    IdCategoria = c.IdCategoria,
                    Nombre = c.Nombre
                })
                .ToListAsync();

            var departamentos = await _context.Departamentos
                .AsNoTracking()
                .OrderBy(d => d.Nombre)
                .Select(d => new DepartamentoSolicitudDto
                {
                    IdDepartamento = d.IdDepartamento,
                    Nombre = d.Nombre
                })
                .ToListAsync();

            int? departamentoPredeterminadoId = null;
            var idUsuario = User.ObtenerIdUsuario();

            if (idUsuario != null)
            {
                var departamentoPerfil = await _context.Usuarios
                    .AsNoTracking()
                    .Where(u => u.IdUsuario == idUsuario.Value)
                    .Select(u => u.Departamento)
                    .FirstOrDefaultAsync();

                var departamentoNormalizado = TextoNormalizado.Normalizar(departamentoPerfil);

                departamentoPredeterminadoId = departamentoNormalizado.Length == 0
                    ? null
                    : departamentos.FirstOrDefault(d =>
                        TextoNormalizado.Normalizar(d.Nombre) == departamentoNormalizado)?.IdDepartamento;
            }

            return Ok(new { categorias, departamentos, departamentoPredeterminadoId });
        }

        [HttpPost]
        public async Task<IActionResult> CrearSolicitud([FromBody] SolicitudCiudadanaGuardarDto datos)
        {
            var idUsuario = User.ObtenerIdUsuario();

            if (idUsuario == null)
                return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            var usuarioExiste = await _context.Usuarios.AnyAsync(u => u.IdUsuario == idUsuario.Value);

            if (!usuarioExiste)
                return Unauthorized(new { mensaje = "La cuenta autenticada ya no existe." });

            var solicitud = new SolicitudesAyudum
            {
                IdUsuario = idUsuario.Value,
                IdCategoria = datos.IdCategoria,
                IdDepartamento = datos.IdDepartamento,
                IdUbicacion = null,
                Titulo = datos.Titulo.Trim(),
                Descripcion = datos.Descripcion.Trim(),
                FechaPublicacion = DateTime.Now,
                Prioridad = EstadosDominio.Canonico(datos.Prioridad, EstadosDominio.Prioridad.Todos),
                Estado = EstadosDominio.Solicitud.Pendiente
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
                    mensaje = "No se pudo guardar la solicitud. Verifica los datos e inténtalo nuevamente."
                });
            }

            var respuesta = await ObtenerRespuestaAsync(solicitud.IdSolicitud, idUsuario.Value);

            return StatusCode(StatusCodes.Status201Created, new
            {
                mensaje = "Tu solicitud se publicó correctamente y quedó en estado Pendiente.",
                solicitud = respuesta
            });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarSolicitud(int id, [FromBody] SolicitudCiudadanaGuardarDto datos)
        {
            var idUsuario = User.ObtenerIdUsuario();

            if (idUsuario == null)
                return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

            var solicitud = await _context.SolicitudesAyuda
                .FirstOrDefaultAsync(s => s.IdSolicitud == id && s.IdUsuario == idUsuario.Value);

            if (solicitud == null)
                return NotFound(new { mensaje = "No se encontró tu solicitud." });

            var bloqueo = await MotivoBloqueoEdicion(solicitud);

            if (bloqueo != null)
                return Conflict(new { mensaje = bloqueo });

            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            solicitud.IdCategoria = datos.IdCategoria;
            solicitud.IdDepartamento = datos.IdDepartamento;
            solicitud.Titulo = datos.Titulo.Trim();
            solicitud.Descripcion = datos.Descripcion.Trim();
            solicitud.Prioridad = EstadosDominio.Canonico(datos.Prioridad, EstadosDominio.Prioridad.Todos);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudieron guardar los cambios." });
            }

            var respuesta = await ObtenerRespuestaAsync(id, idUsuario.Value);

            return Ok(new
            {
                mensaje = "Tu solicitud se actualizó correctamente.",
                solicitud = respuesta
            });
        }

        [HttpPut("{id:int}/cancelar")]
        public async Task<IActionResult> CancelarSolicitud(int id)
        {
            var idUsuario = User.ObtenerIdUsuario();

            if (idUsuario == null)
                return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

            var solicitud = await _context.SolicitudesAyuda
                .FirstOrDefaultAsync(s => s.IdSolicitud == id && s.IdUsuario == idUsuario.Value);

            if (solicitud == null)
                return NotFound(new { mensaje = "No se encontró tu solicitud." });

            var bloqueo = await MotivoBloqueoEdicion(solicitud);

            if (bloqueo != null)
                return Conflict(new { mensaje = bloqueo });

            solicitud.Estado = EstadosDominio.Solicitud.Cancelada;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo cancelar la solicitud." });
            }

            return Ok(new { mensaje = "Tu solicitud se canceló. Se conserva en tu historial." });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarSolicitud(int id)
        {
            var idUsuario = User.ObtenerIdUsuario();

            if (idUsuario == null)
                return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

            var solicitud = await _context.SolicitudesAyuda
                .FirstOrDefaultAsync(s => s.IdSolicitud == id && s.IdUsuario == idUsuario.Value);

            if (solicitud == null)
                return NotFound(new { mensaje = "No se encontró tu solicitud." });

            var tieneAyudas = await _context.Ayudas.AnyAsync(a => a.IdSolicitud == id);

            if (tieneAyudas)
            {
                return Conflict(new
                {
                    mensaje = "Esta solicitud ya tiene ayudas registradas y no puede eliminarse. Si ya no la necesitas, cancélala para conservar el historial."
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
                    mensaje = "No se puede eliminar esta solicitud porque ya tiene registros relacionados."
                });
            }

            return Ok(new { mensaje = "Tu solicitud se eliminó correctamente." });
        }

        private static bool EsEditable(string estado)
        {
            return estado == EstadosDominio.Solicitud.Pendiente ||
                   estado == EstadosDominio.Solicitud.Activa;
        }

        private async Task<string?> MotivoBloqueoEdicion(SolicitudesAyudum solicitud)
        {
            var estado = EstadosDominio.Mostrar(
                solicitud.Estado,
                EstadosDominio.Solicitud.Todos,
                EstadosDominio.Solicitud.Pendiente);

            if (!EsEditable(estado))
                return $"La solicitud está {estado.ToLowerInvariant()} y ya no puede modificarse.";

            var ayudaActiva = await _context.Ayudas.AnyAsync(a =>
                a.IdSolicitud == solicitud.IdSolicitud &&
                a.Estado == EstadosDominio.Ayuda.EnProceso);

            return ayudaActiva
                ? "La solicitud tiene una ayuda en proceso y no puede modificarse."
                : null;
        }

        private async Task<string?> ValidarDatos(SolicitudCiudadanaGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo))
                return "Escribe un título para tu solicitud.";

            if (string.IsNullOrWhiteSpace(datos.Descripcion))
                return "Describe la ayuda que necesitas.";

            if (datos.Titulo.Trim().Length > 100)
                return "El título no puede superar los 100 caracteres.";

            if (datos.Descripcion.Trim().Length > 500)
                return "La descripción no puede superar los 500 caracteres.";

            if (EstadosDominio.Canonico(datos.Prioridad, EstadosDominio.Prioridad.Todos) == null)
                return "Selecciona una prioridad válida.";

            var categoriaValida = await _context.Categorias
                .AnyAsync(c => c.IdCategoria == datos.IdCategoria && c.Estado == true);

            if (!categoriaValida)
                return "Selecciona una categoría activa válida.";

            var departamentoValido = await _context.Departamentos
                .AnyAsync(d => d.IdDepartamento == datos.IdDepartamento);

            if (!departamentoValido)
                return "Selecciona un departamento válido.";

            return null;
        }

        private async Task<SolicitudCiudadanaRespuestaDto?> ObtenerRespuestaAsync(int idSolicitud, int idUsuario)
        {
            var registro = await _context.SolicitudesAyuda
                .AsNoTracking()
                .Where(s => s.IdSolicitud == idSolicitud && s.IdUsuario == idUsuario)
                .Select(s => new
                {
                    s.IdSolicitud,
                    s.IdCategoria,
                    s.IdDepartamento,
                    s.Titulo,
                    s.Descripcion,
                    s.FechaPublicacion,
                    s.Prioridad,
                    s.Estado,
                    Categoria = s.IdCategoriaNavigation != null ? s.IdCategoriaNavigation.Nombre : null,
                    Departamento = s.IdDepartamentoNavigation != null ? s.IdDepartamentoNavigation.Nombre : null,
                    TotalAyudas = s.Ayuda.Count()
                })
                .SingleOrDefaultAsync();

            if (registro == null)
                return null;

            var estado = EstadosDominio.Mostrar(registro.Estado, EstadosDominio.Solicitud.Todos, EstadosDominio.Solicitud.Pendiente);

            return new SolicitudCiudadanaRespuestaDto
            {
                IdSolicitud = registro.IdSolicitud,
                IdCategoria = registro.IdCategoria,
                IdDepartamento = registro.IdDepartamento,
                Titulo = registro.Titulo,
                Descripcion = registro.Descripcion,
                FechaPublicacion = registro.FechaPublicacion,
                Prioridad = EstadosDominio.Mostrar(registro.Prioridad, EstadosDominio.Prioridad.Todos, EstadosDominio.Prioridad.Media),
                Estado = estado,
                Categoria = registro.Categoria ?? "Sin categoría",
                Departamento = registro.Departamento ?? "Sin departamento",
                PuedeEditar = EsEditable(estado),
                PuedeCancelar = EsEditable(estado),
                PuedeEliminar = registro.TotalAyudas == 0
            };
        }
    }

    public class SolicitudCiudadanaGuardarDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una categoría.")]
        public int IdCategoria { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un departamento.")]
        public int IdDepartamento { get; set; }

        [Required(ErrorMessage = "Selecciona una prioridad.")]
        [StringLength(20)]
        public string Prioridad { get; set; } = "Media";

        [Required(ErrorMessage = "El título es obligatorio.")]
        [StringLength(100, ErrorMessage = "El título no puede superar los 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;
    }

    public class SolicitudCiudadanaRespuestaDto
    {
        public int IdSolicitud { get; set; }
        public int? IdCategoria { get; set; }
        public int? IdDepartamento { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public DateTime? FechaPublicacion { get; set; }
        public string Prioridad { get; set; } = "Media";
        public string Estado { get; set; } = "Pendiente";
        public string Categoria { get; set; } = string.Empty;
        public string Departamento { get; set; } = string.Empty;
        public bool PuedeEditar { get; set; }
        public bool PuedeCancelar { get; set; }
        public bool PuedeEliminar { get; set; }
    }

    public class CategoriaSolicitudDto
    {
        public int IdCategoria { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class DepartamentoSolicitudDto
    {
        public int IdDepartamento { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
}
