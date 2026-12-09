using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/reportes")]
    [Authorize(Roles = "Administrador")]
    public class ReportesController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        public ReportesController(
            ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        // GET: api/reportes
        [HttpGet]
        public async Task<IActionResult> ObtenerReportes()
        {
            var reportes = await _context.ReportesComunitarios
                .AsNoTracking()
                .OrderByDescending(r => r.Fecha)
                .ThenByDescending(r => r.IdReporte)
                .Select(r => new ReporteRespuestaDto
                {
                    IdReporte = r.IdReporte,
                    IdUsuario = r.IdUsuario,
                    IdCategoria = r.IdCategoria,
                    IdUbicacion = r.IdUbicacion,
                    Descripcion = r.Descripcion,
                    Estado = r.Estado ?? "Pendiente",
                    Fecha = r.Fecha,
                    FechaResolucion = r.FechaResolucion,

                    Reportante = r.IdUsuarioNavigation != null
                        ? r.IdUsuarioNavigation.Nombres + " " +
                          r.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Categoria = r.IdCategoriaNavigation != null
                        ? r.IdCategoriaNavigation.Nombre
                        : "Sin categoría",

                    Ubicacion = r.IdUbicacionNavigation != null
                        ? r.IdUbicacionNavigation.Direccion + ", " +
                          (r.IdUbicacionNavigation.Departamento ?? "")
                        : "Sin ubicación"
                })
                .ToListAsync();

            reportes.ForEach(r => r.Estado = EstadosDominio.Mostrar(
                r.Estado,
                EstadosDominio.Reporte.Todos,
                EstadosDominio.Reporte.Pendiente));

            return Ok(reportes);
        }

        // GET: api/reportes/catalogos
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
                categorias,
                ubicaciones
            });
        }

        // GET: api/reportes/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var reporte = await _context.ReportesComunitarios
                .AsNoTracking()
                .Include(r => r.IdUsuarioNavigation)
                .Include(r => r.IdCategoriaNavigation)
                .Include(r => r.IdUbicacionNavigation)
                .FirstOrDefaultAsync(r => r.IdReporte == id);

            if (reporte == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte."
                });
            }

            return Ok(MapearRespuesta(reporte));
        }

        // POST: api/reportes
        [HttpPost]
        public async Task<IActionResult> CrearReporte(
            [FromBody] ReporteGuardarDto datos)
        {
            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            var estadoNuevo = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Reporte.Todos)
                ?? EstadosDominio.Reporte.Pendiente;

            var reporte = new ReportesComunitario
            {
                IdUsuario = datos.IdUsuario,
                IdCategoria = datos.IdCategoria,
                IdUbicacion = datos.IdUbicacion,
                Descripcion = datos.Descripcion.Trim(),
                Estado = estadoNuevo,
                Fecha = datos.Fecha ?? DateTime.Now,
                FechaResolucion = estadoNuevo == EstadosDominio.Reporte.Resuelto
                    ? DateTime.Now
                    : null
            };

            _context.ReportesComunitarios.Add(reporte);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo guardar el reporte. Verifica los datos y sus relaciones."
                });
            }

            await _context.Entry(reporte)
                .Reference(r => r.IdUsuarioNavigation)
                .LoadAsync();

            await _context.Entry(reporte)
                .Reference(r => r.IdCategoriaNavigation)
                .LoadAsync();

            await _context.Entry(reporte)
                .Reference(r => r.IdUbicacionNavigation)
                .LoadAsync();

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = reporte.IdReporte },
                MapearRespuesta(reporte));
        }

        // PUT: api/reportes/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarReporte(
            int id,
            [FromBody] ReporteGuardarDto datos)
        {
            var reporte = await _context.ReportesComunitarios
                .FirstOrDefaultAsync(r => r.IdReporte == id);

            if (reporte == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte."
                });
            }

            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            reporte.IdUsuario = datos.IdUsuario;
            reporte.IdCategoria = datos.IdCategoria;
            reporte.IdUbicacion = datos.IdUbicacion;
            reporte.Descripcion = datos.Descripcion.Trim();
            var estadoAnterior = EstadosDominio.Mostrar(
                reporte.Estado,
                EstadosDominio.Reporte.Todos,
                EstadosDominio.Reporte.Pendiente);
            var nuevoEstado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Reporte.Todos)
                ?? EstadosDominio.Reporte.Pendiente;
            reporte.Estado = nuevoEstado;
            reporte.Fecha = datos.Fecha ?? reporte.Fecha;

            if (nuevoEstado == EstadosDominio.Reporte.Resuelto)
            {
                if (estadoAnterior != EstadosDominio.Reporte.Resuelto || reporte.FechaResolucion == null)
                    reporte.FechaResolucion = DateTime.Now;
            }
            else
            {
                reporte.FechaResolucion = null;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios del reporte."
                });
            }

            return Ok(new
            {
                mensaje = "Reporte actualizado correctamente."
            });
        }

        // DELETE: api/reportes/1
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarReporte(int id)
        {
            var reporte = await _context.ReportesComunitarios
                .FirstOrDefaultAsync(r => r.IdReporte == id);

            if (reporte == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte."
                });
            }

            _context.ReportesComunitarios.Remove(reporte);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se puede eliminar el reporte porque tiene registros relacionados."
                });
            }

            return Ok(new
            {
                mensaje = "Reporte eliminado correctamente."
            });
        }

        // Validación de datos y relaciones
        private async Task<string?> ValidarDatos(
            ReporteGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Descripcion))
                return "La descripción del reporte es obligatoria.";

            if (datos.Descripcion.Trim().Length > 500)
                return "La descripción no puede superar los 500 caracteres.";

            if (datos.IdUsuario == null ||
                !await _context.Usuarios.AnyAsync(
                    u => u.IdUsuario == datos.IdUsuario))
            {
                return "Selecciona un usuario válido.";
            }

            if (datos.IdCategoria == null ||
                !await _context.Categorias.AnyAsync(
                    c => c.IdCategoria == datos.IdCategoria &&
                         c.Estado == true))
            {
                return "Selecciona una categoría activa.";
            }

            if (datos.IdUbicacion == null ||
                !await _context.Ubicaciones.AnyAsync(
                    u => u.IdUbicacion == datos.IdUbicacion))
            {
                return "Selecciona una ubicación válida.";
            }

            if (EstadosDominio.Canonico(datos.Estado, EstadosDominio.Reporte.Todos) == null)
            {
                return "El estado seleccionado no es válido.";
            }

            if (datos.Fecha.HasValue && datos.Fecha.Value.Date > DateTime.Today)
            {
                return "La fecha del reporte no puede ser posterior a hoy.";
            }

            return null;
        }

        // Conversión de entidad a DTO
        private static ReporteRespuestaDto MapearRespuesta(
            ReportesComunitario r)
        {
            return new ReporteRespuestaDto
            {
                IdReporte = r.IdReporte,
                IdUsuario = r.IdUsuario,
                IdCategoria = r.IdCategoria,
                IdUbicacion = r.IdUbicacion,
                Descripcion = r.Descripcion,
                Estado = EstadosDominio.Mostrar(r.Estado, EstadosDominio.Reporte.Todos, EstadosDominio.Reporte.Pendiente),
                Fecha = r.Fecha,
                FechaResolucion = r.FechaResolucion,

                Reportante = r.IdUsuarioNavigation != null
                    ? r.IdUsuarioNavigation.Nombres + " " +
                      r.IdUsuarioNavigation.Apellidos
                    : "Usuario no disponible",

                Categoria = r.IdCategoriaNavigation?.Nombre
                    ?? "Sin categoría",

                Ubicacion = r.IdUbicacionNavigation != null
                    ? r.IdUbicacionNavigation.Direccion + ", " +
                      (r.IdUbicacionNavigation.Departamento ?? "")
                    : "Sin ubicación"
            };
        }
    }

    public class ReporteGuardarDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int? IdUsuario { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int? IdCategoria { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int? IdUbicacion { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(20)]
        public string Estado { get; set; } = string.Empty;

        public DateTime? Fecha { get; set; }
    }

    public class ReporteRespuestaDto
    {
        public int IdReporte { get; set; }

        public int? IdUsuario { get; set; }

        public int? IdCategoria { get; set; }

        public int? IdUbicacion { get; set; }

        public string Descripcion { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public DateTime? Fecha { get; set; }

        public DateTime? FechaResolucion { get; set; }

        public string Reportante { get; set; } = string.Empty;

        public string Categoria { get; set; } = string.Empty;

        public string Ubicacion { get; set; } = string.Empty;
    }
}