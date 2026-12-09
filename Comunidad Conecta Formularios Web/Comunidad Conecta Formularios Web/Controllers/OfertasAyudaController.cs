
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/ofertas-ayuda")]
    [Authorize(Roles = "Administrador")]
    public class OfertasAyudaController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        public OfertasAyudaController(
            ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        // GET: api/ofertas-ayuda
        [HttpGet]
        public async Task<IActionResult> ObtenerOfertas()
        {
            var ofertas = await _context.OfertasAyuda
                .AsNoTracking()
                .OrderByDescending(o => o.FechaPublicacion)
                .Select(o => new OfertaRespuestaDto
                {
                    IdOferta = o.IdOferta,
                    IdUsuario = o.IdUsuario,
                    IdCategoria = o.IdCategoria,
                    IdUbicacion = o.IdUbicacion,
                    Titulo = o.Titulo,
                    Descripcion = o.Descripcion,
                    FechaPublicacion = o.FechaPublicacion,
                    Estado = o.Estado,

                    Usuario = o.IdUsuarioNavigation != null
                        ? o.IdUsuarioNavigation.Nombres + " " +
                          o.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Categoria = o.IdCategoriaNavigation != null
                        ? o.IdCategoriaNavigation.Nombre
                        : "Sin categoría",

                    Ubicacion = o.IdUbicacionNavigation != null
                        ? o.IdUbicacionNavigation.Direccion + ", " +
                          (o.IdUbicacionNavigation.Departamento ?? "")
                        : "Sin ubicación",

                    TieneAyudaRelacionada = o.Ayuda.Any(),

                    TieneAyudaActiva = o.Ayuda.Any(a =>
                        a.Estado == EstadosDominio.Ayuda.EnProceso)
                })
                .ToListAsync();

            ofertas.ForEach(o => o.Estado = EstadosDominio.Mostrar(
                o.Estado,
                EstadosDominio.Oferta.Todos,
                EstadosDominio.Oferta.Disponible));

            return Ok(ofertas);
        }

        // GET: api/ofertas-ayuda/catalogos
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

        // GET: api/ofertas-ayuda/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var oferta = await _context.OfertasAyuda
                .AsNoTracking()
                .Where(o => o.IdOferta == id)
                .Select(o => new OfertaRespuestaDto
                {
                    IdOferta = o.IdOferta,
                    IdUsuario = o.IdUsuario,
                    IdCategoria = o.IdCategoria,
                    IdUbicacion = o.IdUbicacion,
                    Titulo = o.Titulo,
                    Descripcion = o.Descripcion,
                    FechaPublicacion = o.FechaPublicacion,
                    Estado = o.Estado,

                    Usuario = o.IdUsuarioNavigation != null
                        ? o.IdUsuarioNavigation.Nombres + " " +
                          o.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Categoria = o.IdCategoriaNavigation != null
                        ? o.IdCategoriaNavigation.Nombre
                        : "Sin categoría",

                    Ubicacion = o.IdUbicacionNavigation != null
                        ? o.IdUbicacionNavigation.Direccion + ", " +
                          (o.IdUbicacionNavigation.Departamento ?? "")
                        : "Sin ubicación",
                    TieneAyudaRelacionada = o.Ayuda.Any(),

                    TieneAyudaActiva = o.Ayuda.Any(a =>
                        a.Estado == EstadosDominio.Ayuda.EnProceso)
                })
                .FirstOrDefaultAsync();

            if (oferta == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la oferta."
                });
            }

            return Ok(oferta);
        }

        // POST: api/ofertas-ayuda
        [HttpPost]
        public async Task<IActionResult> CrearOferta(
            [FromBody] OfertaGuardarDto datos)
        {
            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            var oferta = new OfertasAyudum
            {
                IdUsuario = datos.IdUsuario,
                IdCategoria = datos.IdCategoria,
                IdUbicacion = datos.IdUbicacion is > 0 ? datos.IdUbicacion : null,
                Titulo = datos.Titulo.Trim(),
                Descripcion = datos.Descripcion.Trim(),
                FechaPublicacion =
                    datos.FechaPublicacion ?? DateTime.Now,
                Estado = EstadosDominio.Oferta.Disponible
            };

            _context.OfertasAyuda.Add(oferta);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo registrar la oferta. Verifica los datos y sus relaciones."
                });
            }

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = oferta.IdOferta },
                new
                {
                    mensaje = "Oferta registrada correctamente.",
                    idOferta = oferta.IdOferta
                });
        }

        // PUT: api/ofertas-ayuda/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarOferta(
            int id,
            [FromBody] OfertaGuardarDto datos)
        {
            var oferta = await _context.OfertasAyuda
                .FirstOrDefaultAsync(o => o.IdOferta == id);

            if (oferta == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la oferta."
                });
            }
            if (string.Equals(
            oferta.Estado,
                "Finalizada",
                 StringComparison.OrdinalIgnoreCase))
            {
                return Conflict(new
                {
                    mensaje = "No se puede modificar una oferta que ya está finalizada."
                });
            }
            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            bool tieneAyudaRelacionada =
            await _context.Ayudas.AnyAsync(a => a.IdOferta == id);

            if (tieneAyudaRelacionada)
            {
                return Conflict(new
                {
                    mensaje = "Esta oferta está vinculada a una ayuda y no puede modificarse desde este módulo."
                });
            }

            oferta.IdUsuario = datos.IdUsuario;
            oferta.IdCategoria = datos.IdCategoria;
            oferta.IdUbicacion = datos.IdUbicacion is > 0 ? datos.IdUbicacion : null;
            oferta.Titulo = datos.Titulo.Trim();
            oferta.Descripcion = datos.Descripcion.Trim();
            oferta.FechaPublicacion =
                datos.FechaPublicacion ?? oferta.FechaPublicacion;
           try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios de la oferta."
                });
            }

            return Ok(new
            {
                mensaje = "Oferta actualizada correctamente."
            });
        }

        // DELETE: api/ofertas-ayuda/1
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarOferta(int id)
        {
            var oferta = await _context.OfertasAyuda
                .FirstOrDefaultAsync(o => o.IdOferta == id);

            if (oferta == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró la oferta."
                });
            }
            if (string.Equals(
                oferta.Estado,
                "Finalizada",
                 StringComparison.OrdinalIgnoreCase))
            {
                return Conflict(new
                {
                    mensaje = "No se puede eliminar una oferta que ya está finalizada."
                });
            }

            bool tieneAyudaRelacionada =
                await _context.Ayudas.AnyAsync(a => a.IdOferta == id);

            if (tieneAyudaRelacionada)
            {
                return Conflict(new
                {
                    mensaje = "No se puede eliminar esta oferta porque está relacionada con un registro de AYUDAS."
                });
            }

            _context.OfertasAyuda.Remove(oferta);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo eliminar la oferta porque tiene registros relacionados."
                });
            }

            return Ok(new
            {
                mensaje = "Oferta eliminada correctamente."
            });
        }

        // VALIDACIONES
        private async Task<string?> ValidarDatos(
            OfertaGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo))
                return "El título es obligatorio.";

            if (string.IsNullOrWhiteSpace(datos.Descripcion))
                return "La descripción es obligatoria.";

            if (datos.IdUsuario <= 0 ||
                !await _context.Usuarios.AnyAsync(
                    u => u.IdUsuario == datos.IdUsuario))
            {
                return "Selecciona un usuario válido.";
            }

            if (datos.IdCategoria <= 0 ||
                !await _context.Categorias.AnyAsync(
                    c => c.IdCategoria == datos.IdCategoria &&
                         c.Estado == true))
            {
                return "Selecciona una categoría activa.";
            }

            if (datos.IdUbicacion is > 0 &&
                !await _context.Ubicaciones.AnyAsync(
                    u => u.IdUbicacion == datos.IdUbicacion))
            {
                return "La ubicación seleccionada no existe.";
            }

            if (datos.FechaPublicacion.HasValue &&
                datos.FechaPublicacion.Value.Date > DateTime.Today)
            {
                return "La fecha de publicación no puede ser posterior a hoy.";
            }

            return null;
        }
    }

    // DTO PARA CREAR Y ACTUALIZAR
    public class OfertaGuardarDto
    {
        public int IdUsuario { get; set; }

        public int IdCategoria { get; set; }

        public int? IdUbicacion { get; set; }

        [Required(ErrorMessage = "El título es obligatorio.")]
        [StringLength(100, ErrorMessage = "El título no puede superar los 100 caracteres.")]
        public string Titulo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        public DateTime? FechaPublicacion { get; set; }
    }

    // DTO DE RESPUESTA
    public class OfertaRespuestaDto
    {
        public int IdOferta { get; set; }

        public int? IdUsuario { get; set; }

        public int? IdCategoria { get; set; }

        public int? IdUbicacion { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public DateTime? FechaPublicacion { get; set; }

        public string? Estado { get; set; }

        public string Usuario { get; set; } = string.Empty;

        public string Categoria { get; set; } = string.Empty;

        public string Ubicacion { get; set; } = string.Empty;

        public bool TieneAyudaActiva { get; set; }
        public bool TieneAyudaRelacionada { get; set; }
    }
}
