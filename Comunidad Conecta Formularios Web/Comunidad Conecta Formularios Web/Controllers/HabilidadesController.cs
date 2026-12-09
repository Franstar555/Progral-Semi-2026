using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.DTOs.Catalogos;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/habilidades")]
[Authorize(Roles = "Administrador")]
public sealed class HabilidadesController : ControllerBase
{
    private readonly ComunidadConectaScaffoldContext _context;

    public HabilidadesController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    // GET: api/habilidades?buscar=texto
    [HttpGet]
    public async Task<IActionResult> ObtenerHabilidades([FromQuery] string? buscar, CancellationToken cancelacion)
    {
        var consulta = _context.Habilidades.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            consulta = consulta.Where(h => h.NombreHabilidad.Contains(termino));
        }

        var habilidades = await consulta
            .OrderBy(h => h.NombreHabilidad)
            .Select(h => new HabilidadRespuestaDto
            {
                IdHabilidad = h.IdHabilidad,
                NombreHabilidad = h.NombreHabilidad,
                TotalUsuarios = h.IdUsuarios.Count()
            })
            .ToListAsync(cancelacion);

        return Ok(habilidades);
    }

    // GET: api/habilidades/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> ObtenerHabilidad(int id, CancellationToken cancelacion)
    {
        var habilidad = await _context.Habilidades
            .AsNoTracking()
            .Where(h => h.IdHabilidad == id)
            .Select(h => new HabilidadRespuestaDto
            {
                IdHabilidad = h.IdHabilidad,
                NombreHabilidad = h.NombreHabilidad,
                TotalUsuarios = h.IdUsuarios.Count()
            })
            .FirstOrDefaultAsync(cancelacion);

        if (habilidad == null)
            return NotFound(new { mensaje = "La habilidad no existe." });

        return Ok(habilidad);
    }

    // GET: api/habilidades/1/usuarios
    [HttpGet("{id:int}/usuarios")]
    public async Task<IActionResult> ObtenerUsuariosConHabilidad(int id, CancellationToken cancelacion)
    {
        var existe = await _context.Habilidades.AnyAsync(h => h.IdHabilidad == id, cancelacion);

        if (!existe)
            return NotFound(new { mensaje = "La habilidad no existe." });

        var usuarios = await _context.Usuarios
            .AsNoTracking()
            .Where(u => u.IdHabilidads.Any(h => h.IdHabilidad == id))
            .OrderBy(u => u.Nombres)
            .ThenBy(u => u.Apellidos)
            .Select(u => new
            {
                idUsuario = u.IdUsuario,
                nombreCompleto = u.Nombres + " " + u.Apellidos,
                departamento = u.Departamento ?? "Sin departamento",
                rol = u.Rol
            })
            .ToListAsync(cancelacion);

        return Ok(usuarios);
    }

    // POST: api/habilidades
    [HttpPost]
    public async Task<IActionResult> CrearHabilidad([FromBody] HabilidadGuardarDto datos, CancellationToken cancelacion)
    {
        var nombre = datos.NombreHabilidad?.Trim() ?? string.Empty;
        var error = await ValidarNombreAsync(nombre, null, cancelacion);

        if (error != null)
            return error;

        var habilidad = new Habilidade { NombreHabilidad = nombre };
        _context.Habilidades.Add(habilidad);

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo crear la habilidad. Comprueba que el nombre no esté repetido." });
        }

        return CreatedAtAction(
            nameof(ObtenerHabilidad),
            new { id = habilidad.IdHabilidad },
            new HabilidadRespuestaDto
            {
                IdHabilidad = habilidad.IdHabilidad,
                NombreHabilidad = habilidad.NombreHabilidad,
                TotalUsuarios = 0
            });
    }

    // PUT: api/habilidades/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> EditarHabilidad(int id, [FromBody] HabilidadGuardarDto datos, CancellationToken cancelacion)
    {
        var habilidad = await _context.Habilidades.FirstOrDefaultAsync(h => h.IdHabilidad == id, cancelacion);

        if (habilidad == null)
            return NotFound(new { mensaje = "La habilidad no existe." });

        var nombre = datos.NombreHabilidad?.Trim() ?? string.Empty;
        var error = await ValidarNombreAsync(nombre, id, cancelacion);

        if (error != null)
            return error;

        habilidad.NombreHabilidad = nombre;

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudieron guardar los cambios. Comprueba que el nombre no esté repetido." });
        }

        return Ok(new { mensaje = "Habilidad actualizada correctamente." });
    }

    // DELETE: api/habilidades/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> EliminarHabilidad(int id, CancellationToken cancelacion)
    {
        var habilidad = await _context.Habilidades.FirstOrDefaultAsync(h => h.IdHabilidad == id, cancelacion);

        if (habilidad == null)
            return NotFound(new { mensaje = "La habilidad no existe." });

        var totalUsuarios = await _context.Habilidades
            .Where(h => h.IdHabilidad == id)
            .Select(h => h.IdUsuarios.Count())
            .FirstAsync(cancelacion);

        if (totalUsuarios > 0)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar porque {totalUsuarios} usuario(s) la tienen registrada en su perfil."
            });
        }

        _context.Habilidades.Remove(habilidad);

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo eliminar la habilidad porque tiene registros relacionados." });
        }

        return Ok(new { mensaje = "Habilidad eliminada correctamente." });
    }

    private async Task<IActionResult?> ValidarNombreAsync(string nombre, int? idActual, CancellationToken cancelacion)
    {
        if (nombre.Length < 3)
            return BadRequest(new { mensaje = "El nombre de la habilidad debe tener al menos 3 caracteres." });

        if (nombre.Length > 50)
            return BadRequest(new { mensaje = "El nombre no puede superar los 50 caracteres." });

        var normalizado = TextoNormalizado.Normalizar(nombre);

        var existentes = await _context.Habilidades
            .AsNoTracking()
            .Where(h => idActual == null || h.IdHabilidad != idActual.Value)
            .Select(h => h.NombreHabilidad)
            .ToListAsync(cancelacion);

        if (existentes.Any(existente => TextoNormalizado.Normalizar(existente) == normalizado))
            return Conflict(new { mensaje = "Ya existe una habilidad con ese nombre." });

        return null;
    }
}
