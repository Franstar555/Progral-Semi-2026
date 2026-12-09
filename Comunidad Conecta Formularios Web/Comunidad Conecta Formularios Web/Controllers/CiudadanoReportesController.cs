using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.DTOs.Reportes;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/ciudadano/reportes")]
[Authorize(Roles = "Ciudadano")]
public sealed class CiudadanoReportesController : ControllerBase
{
    private readonly ComunidadConectaScaffoldContext _context;

    public CiudadanoReportesController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerMisReportes(CancellationToken cancelacion)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

        var reportes = await ConsultaReportes(idUsuario.Value)
            .OrderByDescending(r => r.Fecha)
            .ThenByDescending(r => r.IdReporte)
            .ToListAsync(cancelacion);

        await CompletarAsync(reportes, cancelacion);

        return Ok(reportes);
    }

    [HttpGet("catalogos")]
    public async Task<IActionResult> ObtenerCatalogos(CancellationToken cancelacion)
    {
        var categorias = await _context.Categorias
            .AsNoTracking()
            .Where(c => c.Estado == true)
            .OrderBy(c => c.Nombre)
            .Select(c => new { idCategoria = c.IdCategoria, nombre = c.Nombre })
            .ToListAsync(cancelacion);

        var departamentos = await _context.Departamentos
            .AsNoTracking()
            .OrderBy(d => d.Nombre)
            .Select(d => new { idDepartamento = d.IdDepartamento, nombre = d.Nombre })
            .ToListAsync(cancelacion);

        int? departamentoPredeterminadoId = null;
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario != null)
        {
            var departamentoPerfil = await _context.Usuarios
                .AsNoTracking()
                .Where(u => u.IdUsuario == idUsuario.Value)
                .Select(u => u.Departamento)
                .FirstOrDefaultAsync(cancelacion);

            var normalizado = TextoNormalizado.Normalizar(departamentoPerfil);

            departamentoPredeterminadoId = departamentos
                .FirstOrDefault(d => normalizado.Length > 0 && TextoNormalizado.Normalizar(d.nombre) == normalizado)
                ?.idDepartamento;
        }

        return Ok(new { categorias, departamentos, departamentoPredeterminadoId });
    }

    [HttpPost]
    public async Task<IActionResult> CrearReporte(
        [FromBody] ReporteCiudadanoGuardarDto datos,
        CancellationToken cancelacion)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

        var validacion = await ValidarAsync(datos, cancelacion);

        if (validacion.Error != null)
            return BadRequest(new { mensaje = validacion.Error });

        var ubicacion = await CatalogosServicio.ObtenerOCrearUbicacionAsync(
            _context,
            datos.Direccion,
            validacion.Departamento!,
            cancelacion);

        var reporte = new ReportesComunitario
        {
            IdUsuario = idUsuario.Value,
            IdCategoria = datos.IdCategoria,
            IdUbicacionNavigation = ubicacion,
            Descripcion = datos.Descripcion.Trim(),
            Estado = EstadosDominio.Reporte.Pendiente,
            Fecha = DateTime.Now,
            FechaResolucion = null
        };

        _context.ReportesComunitarios.Add(reporte);

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo registrar el reporte. Inténtalo nuevamente." });
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            mensaje = "Tu reporte se registró correctamente. El equipo administrador le dará seguimiento.",
            idReporte = reporte.IdReporte
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> ActualizarReporte(
        int id,
        [FromBody] ReporteCiudadanoGuardarDto datos,
        CancellationToken cancelacion)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

        var reporte = await _context.ReportesComunitarios
            .FirstOrDefaultAsync(r => r.IdReporte == id && r.IdUsuario == idUsuario.Value, cancelacion);

        if (reporte == null)
            return NotFound(new { mensaje = "No se encontró tu reporte." });

        if (!EstadosDominio.Es(reporte.Estado, EstadosDominio.Reporte.Pendiente))
            return Conflict(new { mensaje = "Solo puedes editar reportes que continúan pendientes de revisión." });

        var validacion = await ValidarAsync(datos, cancelacion);

        if (validacion.Error != null)
            return BadRequest(new { mensaje = validacion.Error });

        var ubicacion = await CatalogosServicio.ObtenerOCrearUbicacionAsync(
            _context,
            datos.Direccion,
            validacion.Departamento!,
            cancelacion);

        reporte.IdCategoria = datos.IdCategoria;
        reporte.IdUbicacionNavigation = ubicacion;
        reporte.Descripcion = datos.Descripcion.Trim();

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudieron guardar los cambios del reporte." });
        }

        return Ok(new { mensaje = "Tu reporte se actualizó correctamente." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> EliminarReporte(int id, CancellationToken cancelacion)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

        var reporte = await _context.ReportesComunitarios
            .FirstOrDefaultAsync(r => r.IdReporte == id && r.IdUsuario == idUsuario.Value, cancelacion);

        if (reporte == null)
            return NotFound(new { mensaje = "No se encontró tu reporte." });

        if (!EstadosDominio.Es(reporte.Estado, EstadosDominio.Reporte.Pendiente))
            return Conflict(new { mensaje = "El reporte ya está en seguimiento o resuelto; se conserva como historial." });

        _context.ReportesComunitarios.Remove(reporte);

        try
        {
            await _context.SaveChangesAsync(cancelacion);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo eliminar el reporte." });
        }

        return Ok(new { mensaje = "Tu reporte se eliminó correctamente." });
    }

    private IQueryable<ReporteCiudadanoRespuestaDto> ConsultaReportes(int idUsuario)
    {
        return _context.ReportesComunitarios
            .AsNoTracking()
            .Where(r => r.IdUsuario == idUsuario)
            .Select(r => new ReporteCiudadanoRespuestaDto
            {
                IdReporte = r.IdReporte,
                IdCategoria = r.IdCategoria,
                Categoria = r.IdCategoriaNavigation != null ? r.IdCategoriaNavigation.Nombre : "Sin categoría",
                Direccion = r.IdUbicacionNavigation != null ? r.IdUbicacionNavigation.Direccion : string.Empty,
                Departamento = r.IdUbicacionNavigation != null && r.IdUbicacionNavigation.Departamento != null
                    ? r.IdUbicacionNavigation.Departamento
                    : string.Empty,
                Descripcion = r.Descripcion,
                Estado = r.Estado ?? EstadosDominio.Reporte.Pendiente,
                Fecha = r.Fecha,
                FechaResolucion = r.FechaResolucion
            });
    }

    private async Task CompletarAsync(List<ReporteCiudadanoRespuestaDto> reportes, CancellationToken cancelacion)
    {
        var departamentos = await _context.Departamentos
            .AsNoTracking()
            .Select(d => new { d.IdDepartamento, d.Nombre })
            .ToListAsync(cancelacion);

        foreach (var reporte in reportes)
        {
            reporte.Estado = EstadosDominio.Mostrar(reporte.Estado, EstadosDominio.Reporte.Todos, EstadosDominio.Reporte.Pendiente);
            reporte.PuedeEditar = reporte.Estado == EstadosDominio.Reporte.Pendiente;
            reporte.IdDepartamento = departamentos
                .FirstOrDefault(d => TextoNormalizado.Normalizar(d.Nombre) == TextoNormalizado.Normalizar(reporte.Departamento))
                ?.IdDepartamento;
        }
    }

    private async Task<(string? Error, string? Departamento)> ValidarAsync(
        ReporteCiudadanoGuardarDto datos,
        CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(datos.Direccion))
            return ("Indica la dirección o una referencia del lugar.", null);

        if (datos.Direccion.Trim().Length > 150)
            return ("La dirección no puede superar los 150 caracteres.", null);

        if (string.IsNullOrWhiteSpace(datos.Descripcion) || datos.Descripcion.Trim().Length < 10)
            return ("Describe la situación con al menos 10 caracteres.", null);

        if (datos.Descripcion.Trim().Length > 500)
            return ("La descripción no puede superar los 500 caracteres.", null);

        var categoriaValida = await _context.Categorias
            .AnyAsync(c => c.IdCategoria == datos.IdCategoria && c.Estado == true, cancelacion);

        if (!categoriaValida)
            return ("Selecciona una categoría activa.", null);

        var departamento = await _context.Departamentos
            .AsNoTracking()
            .Where(d => d.IdDepartamento == datos.IdDepartamento)
            .Select(d => d.Nombre)
            .FirstOrDefaultAsync(cancelacion);

        if (departamento == null)
            return ("Selecciona un departamento válido.", null);

        return (null, departamento);
    }
}
