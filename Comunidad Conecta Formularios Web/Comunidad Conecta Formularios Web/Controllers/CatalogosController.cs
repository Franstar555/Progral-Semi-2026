using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.DTOs.Catalogos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/catalogos")]
public sealed class CatalogosController : ControllerBase
{
    private readonly ComunidadConectaScaffoldContext _context;

    public CatalogosController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    // Catálogo público: se usa también en el formulario de registro.
    [AllowAnonymous]
    [HttpGet("departamentos")]
    public async Task<IActionResult> ObtenerDepartamentos(CancellationToken cancelacion)
    {
        var departamentos = await _context.Departamentos
            .AsNoTracking()
            .OrderBy(d => d.Nombre)
            .Select(d => new DepartamentoDto
            {
                IdDepartamento = d.IdDepartamento,
                Nombre = d.Nombre
            })
            .ToListAsync(cancelacion);

        return Ok(departamentos);
    }
}
