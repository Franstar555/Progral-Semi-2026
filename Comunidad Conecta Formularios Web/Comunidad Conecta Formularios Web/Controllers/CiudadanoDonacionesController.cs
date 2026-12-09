using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/ciudadano/donaciones")]
    [Authorize(Roles = "Ciudadano")]
    public class CiudadanoDonacionesController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        public CiudadanoDonacionesController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerMisDonaciones()
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var donaciones = await _context.Donaciones
                .AsNoTracking()
                .Where(d => d.IdUsuario == idUsuario)
                .OrderByDescending(d => d.FechaPublicacion)
                .Select(d => new DonacionCiudadanaDto
                {
                    IdDonacion = d.IdDonacion,
                    IdCategoria = d.IdCategoria,
                    Titulo = d.Titulo,
                    Descripcion = d.Descripcion,
                    FechaPublicacion = d.FechaPublicacion,
                    Estado = d.Estado ?? "Disponible",
                    Categoria = d.IdCategoriaNavigation != null ? d.IdCategoriaNavigation.Nombre : "Sin categoría",
                    NombreBeneficiario = d.IdUsuarioReceptorNavigation != null
                        ? d.IdUsuarioReceptorNavigation.Nombres + " " + d.IdUsuarioReceptorNavigation.Apellidos
                        : null,
                    FechaReserva = d.FechaReserva,
                    FechaEntrega = d.FechaEntrega,
                    PuntoEntrega = d.IdUbicacionNavigation != null
                        ? d.IdUbicacionNavigation.Direccion + (d.IdUbicacionNavigation.Departamento != null
                            ? ", " + d.IdUbicacionNavigation.Departamento
                            : "")
                        : null
                })
                .ToListAsync();

            donaciones.ForEach(d => d.Estado = EstadosDominio.Mostrar(
                d.Estado,
                EstadosDominio.Donacion.Todos,
                EstadosDominio.Donacion.Disponible));

            return Ok(donaciones);
        }

        [HttpGet("recibidas")]
        public async Task<IActionResult> ObtenerDonacionesRecibidas()
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var donaciones = await _context.Donaciones
                .AsNoTracking()
                .Where(d => d.IdUsuarioReceptor == idUsuario)
                .OrderByDescending(d => d.FechaReserva)
                .Select(d => new DonacionRecibidaDto
                {
                    IdDonacion = d.IdDonacion,
                    Titulo = d.Titulo,
                    Descripcion = d.Descripcion,
                    Categoria = d.IdCategoriaNavigation != null ? d.IdCategoriaNavigation.Nombre : "Sin categoría",
                    Donante = d.IdUsuarioNavigation != null
                        ? d.IdUsuarioNavigation.Nombres + " " + d.IdUsuarioNavigation.Apellidos
                        : "Donante no disponible",
                    Estado = d.Estado ?? "En proceso",
                    FechaReserva = d.FechaReserva,
                    FechaEntrega = d.FechaEntrega,
                    PuntoEntrega = d.IdUbicacionNavigation != null
                        ? d.IdUbicacionNavigation.Direccion + (d.IdUbicacionNavigation.Departamento != null
                            ? ", " + d.IdUbicacionNavigation.Departamento
                            : "")
                        : null
                })
                .ToListAsync();

            donaciones.ForEach(d => d.Estado = EstadosDominio.Mostrar(
                d.Estado,
                EstadosDominio.Donacion.Todos,
                EstadosDominio.Donacion.EnProceso));

            return Ok(donaciones);
        }

        [HttpGet("catalogos")]
        public async Task<IActionResult> ObtenerCatalogos()
        {
            var categorias = await _context.Categorias
                .AsNoTracking()
                .Where(c => c.Estado == true)
                .OrderBy(c => c.Nombre)
                .Select(c => new { idCategoria = c.IdCategoria, nombre = c.Nombre })
                .ToListAsync();

            return Ok(new { categorias });
        }

        [HttpPost]
        public async Task<IActionResult> CrearDonacion([FromBody] DonacionCiudadanaGuardarDto datos)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var error = await ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            var existeUsuario = await _context.Usuarios.AnyAsync(u => u.IdUsuario == idUsuario);
            if (!existeUsuario) return Unauthorized(new { mensaje = "La cuenta autenticada ya no existe." });

            var donacion = new Donacione
            {
                IdUsuario = idUsuario,
                IdCategoria = datos.IdCategoria,
                IdUbicacion = null,
                Titulo = datos.Titulo.Trim(),
                Descripcion = datos.Descripcion.Trim(),
                FechaPublicacion = DateTime.Now,
                Estado = EstadosDominio.Donacion.Disponible,
                IdUsuarioReceptor = null,
                FechaReserva = null,
                FechaEntrega = null
            };

            _context.Donaciones.Add(donacion);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo publicar la donación. Verifica los datos e inténtalo nuevamente." });
            }

            return StatusCode(StatusCodes.Status201Created, new
            {
                mensaje = "Tu donación se publicó correctamente.",
                idDonacion = donacion.IdDonacion
            });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarDonacion(int id, [FromBody] DonacionCiudadanaGuardarDto datos)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var donacion = await _context.Donaciones
                .FirstOrDefaultAsync(d => d.IdDonacion == id && d.IdUsuario == idUsuario);

            if (donacion == null) return NotFound(new { mensaje = "No se encontró tu publicación." });

            if (!EsEstado(donacion.Estado, "Disponible"))
                return Conflict(new { mensaje = "Solo puedes editar donaciones que continúen disponibles." });

            var error = await ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            donacion.IdCategoria = datos.IdCategoria;
            donacion.Titulo = datos.Titulo.Trim();
            donacion.Descripcion = datos.Descripcion.Trim();

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudieron guardar los cambios de la donación." });
            }

            return Ok(new { mensaje = "Tu donación se actualizó correctamente." });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarDonacion(int id)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var donacion = await _context.Donaciones
                .FirstOrDefaultAsync(d => d.IdDonacion == id && d.IdUsuario == idUsuario);

            if (donacion == null) return NotFound(new { mensaje = "No se encontró tu publicación." });

            if (!EsEstado(donacion.Estado, "Disponible"))
                return Conflict(new { mensaje = "Solo puedes retirar donaciones que continúen disponibles." });

            _context.Donaciones.Remove(donacion);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo retirar la donación porque tiene registros relacionados." });
            }

            return Ok(new { mensaje = "Tu donación se retiró correctamente." });
        }

        private bool ObtenerIdUsuario(out int idUsuario)
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(valor, out idUsuario) && idUsuario > 0;
        }

        private async Task<string?> ValidarDatos(DonacionCiudadanaGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo)) return "Escribe un título para la donación.";
            if (datos.Titulo.Trim().Length > 100) return "El título no puede superar los 100 caracteres.";
            if (string.IsNullOrWhiteSpace(datos.Descripcion)) return "Describe qué artículo o recurso deseas donar.";
            if (datos.Descripcion.Trim().Length > 500) return "La descripción no puede superar los 500 caracteres.";

            bool categoriaValida = await _context.Categorias.AnyAsync(c =>
                c.IdCategoria == datos.IdCategoria && c.Estado == true);
            if (!categoriaValida) return "Selecciona una categoría activa válida.";

            return null;
        }

        private static bool EsEstado(string? actual, string esperado)
        {
            return string.Equals(actual?.Trim(), esperado, StringComparison.OrdinalIgnoreCase);
        }
    }

    public class DonacionCiudadanaGuardarDto
    {
        [Range(1, int.MaxValue)]
        public int IdCategoria { get; set; }

        [Required, StringLength(100)]
        public string Titulo { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;
    }

    public class DonacionCiudadanaDto
    {
        public int IdDonacion { get; set; }
        public int? IdCategoria { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public DateTime? FechaPublicacion { get; set; }
        public string Estado { get; set; } = "Disponible";
        public string Categoria { get; set; } = string.Empty;
        public string? NombreBeneficiario { get; set; }
        public DateTime? FechaReserva { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string? PuntoEntrega { get; set; }
    }

    public class DonacionRecibidaDto
    {
        public int IdDonacion { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string Donante { get; set; } = string.Empty;
        public string Estado { get; set; } = "En proceso";
        public DateTime? FechaReserva { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string? PuntoEntrega { get; set; }
    }
}
