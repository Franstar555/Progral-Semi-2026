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
    [Route("api/ciudadano/ofertas")]
    [Authorize(Roles = "Ciudadano")]
    public class CiudadanoOfertasController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        public CiudadanoOfertasController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerMisOfertas()
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var ofertas = await _context.OfertasAyuda
                .AsNoTracking()
                .Where(o => o.IdUsuario == idUsuario)
                .OrderByDescending(o => o.FechaPublicacion)
                .Select(o => new OfertaCiudadanaDto
                {
                    IdOferta = o.IdOferta,
                    IdCategoria = o.IdCategoria,
                    Titulo = o.Titulo,
                    Descripcion = o.Descripcion,
                    FechaPublicacion = o.FechaPublicacion,
                    Estado = o.Estado ?? "Disponible",
                    Categoria = o.IdCategoriaNavigation != null
                        ? o.IdCategoriaNavigation.Nombre
                        : "Sin categoría",
                    TieneAyudaRelacionada = o.Ayuda.Any()
                })
                .ToListAsync();

            ofertas.ForEach(o => o.Estado = EstadosDominio.Mostrar(
                o.Estado,
                EstadosDominio.Oferta.Todos,
                EstadosDominio.Oferta.Disponible));

            return Ok(ofertas);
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
        public async Task<IActionResult> CrearOferta([FromBody] OfertaCiudadanaGuardarDto datos)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var error = await ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            var existeUsuario = await _context.Usuarios.AnyAsync(u => u.IdUsuario == idUsuario);
            if (!existeUsuario) return Unauthorized(new { mensaje = "La cuenta autenticada ya no existe." });

            var oferta = new OfertasAyudum
            {
                IdUsuario = idUsuario,
                IdCategoria = datos.IdCategoria,
                // No se asigna una ubicación hasta definir el uso de UBICACIONES.
                IdUbicacion = null,
                Titulo = datos.Titulo.Trim(),
                Descripcion = datos.Descripcion.Trim(),
                FechaPublicacion = DateTime.Now,
                Estado = EstadosDominio.Oferta.Disponible
            };

            _context.OfertasAyuda.Add(oferta);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo publicar la oferta. Verifica los datos e inténtalo nuevamente." });
            }

            return StatusCode(StatusCodes.Status201Created, new
            {
                mensaje = "Tu oferta se publicó correctamente.",
                idOferta = oferta.IdOferta
            });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarOferta(int id, [FromBody] OfertaCiudadanaGuardarDto datos)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var oferta = await _context.OfertasAyuda
                .FirstOrDefaultAsync(o => o.IdOferta == id && o.IdUsuario == idUsuario);

            if (oferta == null) return NotFound(new { mensaje = "No se encontró tu oferta." });

            if (!string.Equals(oferta.Estado, "Disponible", StringComparison.OrdinalIgnoreCase))
                return Conflict(new { mensaje = "Solo puedes editar ofertas que continúen disponibles." });

            bool tieneAyudaRelacionada = await _context.Ayudas.AnyAsync(a => a.IdOferta == id);
            if (tieneAyudaRelacionada)
                return Conflict(new { mensaje = "Esta oferta ya está vinculada a una ayuda y no puede modificarse." });

            var error = await ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            oferta.IdCategoria = datos.IdCategoria;
            oferta.Titulo = datos.Titulo.Trim();
            oferta.Descripcion = datos.Descripcion.Trim();

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudieron guardar los cambios de la oferta." });
            }

            return Ok(new { mensaje = "Tu oferta se actualizó correctamente." });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarOferta(int id)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var oferta = await _context.OfertasAyuda
                .FirstOrDefaultAsync(o => o.IdOferta == id && o.IdUsuario == idUsuario);

            if (oferta == null) return NotFound(new { mensaje = "No se encontró tu oferta." });

            if (!string.Equals(oferta.Estado, "Disponible", StringComparison.OrdinalIgnoreCase))
                return Conflict(new { mensaje = "Solo puedes retirar ofertas que continúen disponibles." });

            bool tieneAyudaRelacionada = await _context.Ayudas.AnyAsync(a => a.IdOferta == id);
            if (tieneAyudaRelacionada)
                return Conflict(new { mensaje = "No puedes retirar esta oferta porque ya está vinculada a una ayuda." });

            _context.OfertasAyuda.Remove(oferta);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo retirar la oferta porque tiene registros relacionados." });
            }

            return Ok(new { mensaje = "Tu oferta se retiró correctamente." });
        }

        private bool ObtenerIdUsuario(out int idUsuario)
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(valor, out idUsuario) && idUsuario > 0;
        }

        private async Task<string?> ValidarDatos(OfertaCiudadanaGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo)) return "Escribe un título para tu oferta.";
            if (datos.Titulo.Trim().Length > 100) return "El título no puede superar los 100 caracteres.";
            if (string.IsNullOrWhiteSpace(datos.Descripcion)) return "Describe qué puedes ofrecer.";
            if (datos.Descripcion.Trim().Length > 500) return "La descripción no puede superar los 500 caracteres.";

            bool categoriaValida = await _context.Categorias.AnyAsync(c =>
                c.IdCategoria == datos.IdCategoria && c.Estado == true);
            if (!categoriaValida) return "Selecciona una categoría activa válida.";

            return null;
        }
    }

    public class OfertaCiudadanaGuardarDto
    {
        [Range(1, int.MaxValue)]
        public int IdCategoria { get; set; }

        [Required, StringLength(100)]
        public string Titulo { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Descripcion { get; set; } = string.Empty;
    }

    public class OfertaCiudadanaDto
    {
        public int IdOferta { get; set; }
        public int? IdCategoria { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public DateTime? FechaPublicacion { get; set; }
        public string Estado { get; set; } = "Disponible";
        public string Categoria { get; set; } = string.Empty;
        public bool TieneAyudaRelacionada { get; set; }
    }
}
