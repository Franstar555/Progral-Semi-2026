
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.DTOs.Categorias;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[Authorize(Roles = "Administrador")]
[ApiController]
[Route("api/categorias")]
public class CategoriasController : ControllerBase
{
    private readonly ComunidadConectaScaffoldContext _context;

    public CategoriasController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    // GET: api/categorias
    // GET: api/categorias?buscar=alimentos
    // GET: api/categorias?estado=true

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoriaRespuestaDto>>>
        ObtenerCategorias(
            [FromQuery] string? buscar,
            [FromQuery] bool? estado)
    {
        var consulta = _context.Categorias.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            string termino = buscar.Trim();

            consulta = consulta.Where(c =>
                c.Nombre.Contains(termino) ||
                (c.Descripcion != null &&
                 c.Descripcion.Contains(termino)));
        }

        if (estado.HasValue)
        {
            consulta = consulta.Where(c => c.Estado == estado.Value);
        }

        var categorias = await consulta
            .OrderBy(c => c.Nombre)
            .Select(c => new CategoriaRespuestaDto
            {
                IdCategoria = c.IdCategoria,
                Nombre = c.Nombre,
                Descripcion = c.Descripcion,
                Estado = c.Estado
            })
            .ToListAsync();

        return Ok(categorias);
    }

    // GET: api/categorias/1

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoriaRespuestaDto>>
        ObtenerCategoria(int id)
    {
        if (id <= 0)
            return BadRequest(new
            {
                mensaje = "El identificador debe ser mayor que cero."
            });

        var categoria = await _context.Categorias
            .AsNoTracking()
            .Where(c => c.IdCategoria == id)
            .Select(c => new CategoriaRespuestaDto
            {
                IdCategoria = c.IdCategoria,
                Nombre = c.Nombre,
                Descripcion = c.Descripcion,
                Estado = c.Estado
            })
            .FirstOrDefaultAsync();

        if (categoria == null)
            return NotFound(new
            {
                mensaje = "La categoría no existe."
            });

        return Ok(categoria);
    }

    // POST: api/categorias

    [HttpPost]
    public async Task<ActionResult<CategoriaRespuestaDto>>
        CrearCategoria([FromBody] CategoriaGuardarDto datos)
    {
        string nombre = datos.Nombre.Trim();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            return BadRequest(new
            {
                mensaje = "El nombre de la categoría no puede estar vacío."
            });
        }

        if (await _context.Categorias.AnyAsync(c => c.Nombre == nombre))
        {
            return Conflict(new { mensaje = "Ya existe una categoría con ese nombre." });
        }

        var categoria = new Categoria
        {
            Nombre = nombre,
            Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion)
                ? null
                : datos.Descripcion.Trim(),
            Estado = datos.Estado ?? true
        };

        _context.Categorias.Add(categoria);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo crear la categoría. Comprueba que el nombre no esté repetido." });
        }

        var respuesta = ConvertirDto(categoria);

        return CreatedAtAction(
            nameof(ObtenerCategoria),
            new { id = categoria.IdCategoria },
            respuesta);
    }

    // PUT: api/categorias/1

    [HttpPut("{id:int}")]
    public async Task<IActionResult> EditarCategoria(
        int id,
        [FromBody] CategoriaGuardarDto datos)
    {
        if (id <= 0)
            return BadRequest(new
            {
                mensaje = "El identificador no es válido."
            });

        var categoria = await _context.Categorias
            .FirstOrDefaultAsync(c => c.IdCategoria == id);

        if (categoria == null)
            return NotFound(new
            {
                mensaje = "La categoría no existe."
            });

        string nombre = datos.Nombre.Trim();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            return BadRequest(new
            {
                mensaje = "El nombre de la categoría no puede estar vacío."
            });
        }

        if (await _context.Categorias.AnyAsync(c =>
            c.IdCategoria != id && c.Nombre == nombre))
        {
            return Conflict(new { mensaje = "Ya existe otra categoría con ese nombre." });
        }

        categoria.Nombre = nombre;

        categoria.Descripcion =
            string.IsNullOrWhiteSpace(datos.Descripcion)
                ? null
                : datos.Descripcion.Trim();

        // Si no se envía Estado, se conserva el valor existente.
        if (datos.Estado.HasValue)
        {
            categoria.Estado = datos.Estado.Value;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudieron guardar los cambios. Comprueba que el nombre no esté repetido." });
        }

        return Ok(new
        {
            mensaje = "Categoría actualizada correctamente.",
            categoria = ConvertirDto(categoria)
        });
    }

    // DELETE: api/categorias/1

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> EliminarCategoria(int id)
    {
        if (id <= 0)
            return BadRequest(new
            {
                mensaje = "El identificador no es válido."
            });

        var categoria = await _context.Categorias
            .FirstOrDefaultAsync(c => c.IdCategoria == id);

        if (categoria == null)
            return NotFound(new
            {
                mensaje = "La categoría no existe."
            });

        // Comprobar registros relacionados antes de eliminar.

        int donaciones = await _context.Donaciones
            .CountAsync(d => d.IdCategoria == id);

        int solicitudes = await _context.SolicitudesAyuda
            .CountAsync(s => s.IdCategoria == id);

        int ofertas = await _context.OfertasAyuda
            .CountAsync(o => o.IdCategoria == id);

        int reportes = await _context.ReportesComunitarios
            .CountAsync(r => r.IdCategoria == id);

        int totalReferencias =
            donaciones + solicitudes + ofertas + reportes;

        if (totalReferencias > 0)
        {
            return Conflict(new
            {
                mensaje = "No se puede eliminar esta categoría porque tiene registros relacionados. Puedes desactivarla en su lugar.",
                referencias = new
                {
                    donaciones,
                    solicitudes,
                    ofertas,
                    reportes,
                    total = totalReferencias
                }
            });
        }

        _context.Categorias.Remove(categoria);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Protección adicional ante nuevas relaciones
            // creadas mientras se realizaba la eliminación.

            return Conflict(new
            {
                mensaje = "No se pudo eliminar la categoría porque existen registros relacionados."
            });
        }

        return Ok(new
        {
            mensaje = "Categoría eliminada correctamente."
        });
    }

    private static CategoriaRespuestaDto ConvertirDto(
        Categoria categoria)
    {
        return new CategoriaRespuestaDto
        {
            IdCategoria = categoria.IdCategoria,
            Nombre = categoria.Nombre,
            Descripcion = categoria.Descripcion,
            Estado = categoria.Estado
        };
    }
}
