using System.Data;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/ciudadano/actividades")]
[Authorize(Roles = "Ciudadano")]
public sealed class CiudadanoActividadesController : ControllerBase
{
    private const string Inscrito = EstadosDominio.Participacion.Inscrito;
    private const string Asistio = EstadosDominio.Participacion.Asistio;
    private const string Cancelado = EstadosDominio.Participacion.Cancelado;

    private readonly ComunidadConectaScaffoldContext _context;

    public CiudadanoActividadesController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerActividades(CancellationToken cancellationToken)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized();

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var id = idUsuario.Value;

        var actividades = await _context.Actividades
            .AsNoTracking()
            .Where(a =>
                ((a.Estado == EstadosDominio.Actividad.Programada || a.Estado == EstadosDominio.Actividad.EnCurso) && a.Fecha >= hoy) ||
                a.ParticipantesActividads.Any(p => p.IdUsuario == id))
            .OrderBy(a => a.Fecha)
            .ThenBy(a => a.Hora)
            .Select(a => new
            {
                a.IdActividad,
                a.Titulo,
                a.Descripcion,
                a.Fecha,
                a.Hora,
                a.Cupos,
                a.Estado,
                Organizador = a.IdUsuarioNavigation == null
                    ? "Comunidad Conecta"
                    : a.IdUsuarioNavigation.Nombres + " " + a.IdUsuarioNavigation.Apellidos,
                Direccion = a.IdUbicacionNavigation == null ? null : a.IdUbicacionNavigation.Direccion,
                Departamento = a.IdUbicacionNavigation == null ? null : a.IdUbicacionNavigation.Departamento,
                Inscritos = a.ParticipantesActividads.Count(p =>
                    p.Estado == null || p.Estado == Inscrito || p.Estado == Asistio),
                MiEstado = a.ParticipantesActividads
                    .Where(p => p.IdUsuario == id)
                    .Select(p => p.Estado ?? Inscrito)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var resultado = actividades.Select(a =>
        {
            var estado = EstadosDominio.Mostrar(a.Estado, EstadosDominio.Actividad.Todos, EstadosDominio.Actividad.Programada);
            var miEstado = a.MiEstado == null
                ? null
                : EstadosDominio.Mostrar(a.MiEstado, EstadosDominio.Participacion.Todos, Inscrito);
            var abierta = (estado == EstadosDominio.Actividad.Programada || estado == EstadosDominio.Actividad.EnCurso) &&
                          a.Fecha >= hoy;
            var lugar = a.Direccion == null && a.Departamento == null
                ? "Lugar por confirmar"
                : CatalogosServicio.DescribirUbicacion(a.Direccion, a.Departamento);

            return new ActividadCiudadanaDto
            {
                IdActividad = a.IdActividad,
                Titulo = a.Titulo,
                Descripcion = a.Descripcion,
                Fecha = a.Fecha.ToString("yyyy-MM-dd"),
                Hora = a.Hora.ToString("HH:mm"),
                Lugar = lugar,
                Cupos = a.Cupos,
                Inscritos = a.Inscritos,
                Estado = estado,
                Organizador = a.Organizador.Trim(),
                MiInscripcion = miEstado == Inscrito || miEstado == Asistio,
                MiEstado = miEstado,
                AdmiteInscripcion = abierta && a.Inscritos < a.Cupos,
                PuedeCancelar = abierta && miEstado == Inscrito
            };
        }).ToList();

        return Ok(resultado);
    }

    [HttpPost("{id:int}/inscripcion")]
    public async Task<IActionResult> Inscribirme(int id, CancellationToken cancellationToken)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized();

        await using var transaccion = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var actividad = await _context.Actividades
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.IdActividad == id, cancellationToken);

            if (actividad == null)
                return NotFound(new { mensaje = "La actividad no existe." });

            if (!EstadosDominio.Es(actividad.Estado, EstadosDominio.Actividad.Programada) &&
                !EstadosDominio.Es(actividad.Estado, EstadosDominio.Actividad.EnCurso))
            {
                return Conflict(new { mensaje = "Esta actividad ya no admite inscripciones." });
            }

            if (actividad.Fecha < DateOnly.FromDateTime(DateTime.Today))
                return Conflict(new { mensaje = "La fecha de esta actividad ya pasó." });

            var participacionActual = await _context.ParticipantesActividads
                .FirstOrDefaultAsync(p => p.IdActividad == id && p.IdUsuario == idUsuario.Value, cancellationToken);

            if (participacionActual != null &&
                !EstadosDominio.Es(participacionActual.Estado, Cancelado))
            {
                return Conflict(new { mensaje = "Ya estás inscrito en esta actividad." });
            }

            var inscritos = await _context.ParticipantesActividads
                .CountAsync(p => p.IdActividad == id &&
                    (p.Estado == null || p.Estado == Inscrito || p.Estado == Asistio), cancellationToken);

            if (inscritos >= actividad.Cupos)
                return Conflict(new { mensaje = "Esta actividad ya no tiene cupos disponibles." });

            if (participacionActual == null)
            {
                _context.ParticipantesActividads.Add(new ParticipantesActividad
                {
                    IdActividad = id,
                    IdUsuario = idUsuario.Value,
                    FechaRegistro = DateTime.Now,
                    Estado = Inscrito
                });
            }
            else
            {
                participacionActual.Estado = Inscrito;
                participacionActual.FechaRegistro = DateTime.Now;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            return Ok(new { mensaje = "Tu inscripción se registró correctamente." });
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync(cancellationToken);
            return Conflict(new { mensaje = "No se pudo registrar tu inscripción. Verifica si ya estás inscrito e inténtalo nuevamente." });
        }
    }

    [HttpDelete("{id:int}/inscripcion")]
    public async Task<IActionResult> CancelarInscripcion(int id, CancellationToken cancellationToken)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized();

        var participacion = await _context.ParticipantesActividads
            .Include(p => p.IdActividadNavigation)
            .FirstOrDefaultAsync(p => p.IdActividad == id && p.IdUsuario == idUsuario.Value, cancellationToken);

        if (participacion == null || EstadosDominio.Es(participacion.Estado, Cancelado))
            return NotFound(new { mensaje = "No tienes una inscripción activa para esta actividad." });

        if (EstadosDominio.Es(participacion.Estado, Asistio))
            return Conflict(new { mensaje = "Tu asistencia ya fue registrada; la inscripción no puede cancelarse." });

        if (participacion.IdActividadNavigation != null &&
            participacion.IdActividadNavigation.Fecha < DateOnly.FromDateTime(DateTime.Today))
        {
            return Conflict(new { mensaje = "La actividad ya se realizó; la inscripción no puede cancelarse." });
        }

        participacion.Estado = Cancelado;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "No se pudo cancelar tu inscripción." });
        }

        return Ok(new { mensaje = "Tu inscripción se canceló correctamente." });
    }
}

public sealed class ActividadCiudadanaDto
{
    public int IdActividad { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Fecha { get; set; } = string.Empty;
    public string Hora { get; set; } = string.Empty;
    public string Lugar { get; set; } = string.Empty;
    public int Cupos { get; set; }
    public int Inscritos { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string Organizador { get; set; } = string.Empty;
    public bool MiInscripcion { get; set; }
    public string? MiEstado { get; set; }
    public bool AdmiteInscripcion { get; set; }
    public bool PuedeCancelar { get; set; }
}
