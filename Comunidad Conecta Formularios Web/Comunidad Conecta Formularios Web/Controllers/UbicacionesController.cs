using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.DTOs.Catalogos;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/ubicaciones")]
[Authorize(Roles = "Administrador")]
public sealed class UbicacionesController : ControllerBase
{
    private readonly ComunidadConectaScaffoldContext _context;

    public UbicacionesController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    // GET: api/ubicaciones?departamento=San%20Salvador&buscar=parque
    [HttpGet]
    public async Task<IActionResult> ObtenerUbicaciones(
        [FromQuery] string? departamento,
        [FromQuery] string? buscar,
        CancellationToken cancelacion)
    {
        var consulta = _context.Ubicaciones.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(departamento))
        {
            var filtro = departamento.Trim();
            consulta = consulta.Where(u => u.Departamento == filtro);
        }

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var termino = buscar.Trim();
            consulta = consulta.Where(u => u.Direccion.Contains(termino));
        }

        var ubicaciones = await Proyectar(consulta)
            .OrderBy(u => u.Departamento)
            .ThenBy(u => u.Direccion)
            .ToListAsync(cancelacion);

        ubicaciones.ForEach(CompletarTotal);

        return Ok(ubicaciones);
    }

    // GET: api/ubicaciones/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> ObtenerUbicacion(int id, CancellationToken cancelacion)
    {
        var ubicacion = await Proyectar(_context.Ubicaciones.AsNoTracking().Where(u => u.IdUbicacion == id))
            .FirstOrDefaultAsync(cancelacion);

        if (ubicacion == null)
            return NotFound(new { mensaje = "La ubicación no existe." });

        CompletarTotal(ubicacion);

        return Ok(ubicacion);
    }

    // POST: api/ubicaciones
    [HttpPost]
    public async Task<IActionResult> CrearUbicacion([FromBody] UbicacionGuardarDto datos, CancellationToken cancelacion)
    {
        var validacion = await ValidarAsync(datos, null, cancelacion);

        if (validacion.Error != null)
            return validacion.Error;

        var ubicacion = new Ubicacione
        {
            Direccion = datos.Direccion.Trim(),
            Departamento = validacion.Departamento,
            Latitud = datos.Latitud,
            Longitud = datos.Longitud
        };

        _context.Ubicaciones.Add(ubicacion);

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo registrar la ubicación. Verifica los datos." });
        }

        return CreatedAtAction(
            nameof(ObtenerUbicacion),
            new { id = ubicacion.IdUbicacion },
            new { mensaje = "Ubicación registrada correctamente.", idUbicacion = ubicacion.IdUbicacion });
    }

    // PUT: api/ubicaciones/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> EditarUbicacion(int id, [FromBody] UbicacionGuardarDto datos, CancellationToken cancelacion)
    {
        var ubicacion = await _context.Ubicaciones.FirstOrDefaultAsync(u => u.IdUbicacion == id, cancelacion);

        if (ubicacion == null)
            return NotFound(new { mensaje = "La ubicación no existe." });

        var validacion = await ValidarAsync(datos, id, cancelacion);

        if (validacion.Error != null)
            return validacion.Error;

        var cambiaDepartamento = !EstadosDominio.Es(ubicacion.Departamento, validacion.Departamento ?? string.Empty);

        if (cambiaDepartamento)
        {
            var solicitudesConOtroDepartamento = await _context.SolicitudesAyuda
                .AnyAsync(s => s.IdUbicacion == id &&
                               s.IdDepartamentoNavigation != null &&
                               s.IdDepartamentoNavigation.Nombre != validacion.Departamento,
                          cancelacion);

            if (solicitudesConOtroDepartamento)
            {
                return Conflict(new
                {
                    mensaje = "Hay solicitudes de otro departamento que usan esta ubicación. Registra una ubicación nueva en lugar de cambiar el departamento."
                });
            }
        }

        ubicacion.Direccion = datos.Direccion.Trim();
        ubicacion.Departamento = validacion.Departamento;
        ubicacion.Latitud = datos.Latitud;
        ubicacion.Longitud = datos.Longitud;

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudieron guardar los cambios de la ubicación." });
        }

        return Ok(new { mensaje = "Ubicación actualizada correctamente." });
    }

    // DELETE: api/ubicaciones/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> EliminarUbicacion(int id, CancellationToken cancelacion)
    {
        var ubicacion = await Proyectar(_context.Ubicaciones.AsNoTracking().Where(u => u.IdUbicacion == id))
            .FirstOrDefaultAsync(cancelacion);

        if (ubicacion == null)
            return NotFound(new { mensaje = "La ubicación no existe." });

        CompletarTotal(ubicacion);

        if (ubicacion.TotalUsos > 0)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar porque {ubicacion.TotalUsos} registro(s) la utilizan (solicitudes: {ubicacion.Solicitudes}, ofertas: {ubicacion.Ofertas}, donaciones: {ubicacion.Donaciones}, mascotas: {ubicacion.Mascotas}, reportes: {ubicacion.Reportes}, actividades: {ubicacion.Actividades})."
            });
        }

        var entidad = await _context.Ubicaciones.FirstAsync(u => u.IdUbicacion == id, cancelacion);
        _context.Ubicaciones.Remove(entidad);

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo eliminar la ubicación porque tiene registros relacionados." });
        }

        return Ok(new { mensaje = "Ubicación eliminada correctamente." });
    }

    private static IQueryable<UbicacionRespuestaDto> Proyectar(IQueryable<Ubicacione> consulta)
    {
        return consulta.Select(u => new UbicacionRespuestaDto
        {
            IdUbicacion = u.IdUbicacion,
            Direccion = u.Direccion,
            Departamento = u.Departamento,
            Latitud = u.Latitud,
            Longitud = u.Longitud,
            Solicitudes = u.SolicitudesAyuda.Count(),
            Ofertas = u.OfertasAyuda.Count(),
            Donaciones = u.Donaciones.Count(),
            Mascotas = u.Mascota.Count(),
            Reportes = u.ReportesComunitarios.Count(),
            Actividades = u.Actividades.Count()
        });
    }

    private static void CompletarTotal(UbicacionRespuestaDto ubicacion)
    {
        ubicacion.TotalUsos = ubicacion.Solicitudes + ubicacion.Ofertas + ubicacion.Donaciones +
                              ubicacion.Mascotas + ubicacion.Reportes + ubicacion.Actividades;
    }

    private async Task<(IActionResult? Error, string? Departamento)> ValidarAsync(
        UbicacionGuardarDto datos,
        int? idActual,
        CancellationToken cancelacion)
    {
        var direccion = datos.Direccion?.Trim() ?? string.Empty;

        if (direccion.Length < 5)
            return (BadRequest(new { mensaje = "La dirección debe tener al menos 5 caracteres." }), null);

        if (direccion.Length > 150)
            return (BadRequest(new { mensaje = "La dirección no puede superar los 150 caracteres." }), null);

        if (datos.Latitud.HasValue != datos.Longitud.HasValue)
            return (BadRequest(new { mensaje = "Indica latitud y longitud juntas o deja ambas vacías." }), null);

        if (datos.Latitud is < -90m or > 90m || datos.Longitud is < -180m or > 180m)
            return (BadRequest(new { mensaje = "Las coordenadas están fuera de rango." }), null);

        var departamento = await CatalogosServicio.ResolverDepartamentoAsync(_context, datos.Departamento, cancelacion);

        if (!departamento.EsValido || departamento.Nombre == null)
            return (BadRequest(new { mensaje = "Selecciona un departamento del catálogo." }), null);

        var duplicada = await _context.Ubicaciones.AnyAsync(u =>
            u.Direccion == direccion &&
            u.Departamento == departamento.Nombre &&
            (idActual == null || u.IdUbicacion != idActual.Value),
            cancelacion);

        if (duplicada)
            return (Conflict(new { mensaje = "Ya existe una ubicación con esa dirección en el mismo departamento." }), null);

        return (null, departamento.Nombre);
    }
}
