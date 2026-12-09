using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/analitica")]
[Authorize(Roles = "Administrador")]
public sealed class AnaliticaController : ControllerBase
{
    private const string Inscrito = EstadosDominio.Participacion.Inscrito;
    private const string Asistio = EstadosDominio.Participacion.Asistio;

    private readonly ComunidadConectaScaffoldContext _context;

    public AnaliticaController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    // GET: api/analitica/resumen
    [HttpGet("resumen")]
    public async Task<IActionResult> ObtenerResumen(CancellationToken cancelacion)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);

        return Ok(new
        {
            usuarios = await _context.Usuarios.CountAsync(cancelacion),
            solicitudes = await _context.SolicitudesAyuda.CountAsync(cancelacion),
            solicitudesAbiertas = await _context.SolicitudesAyuda.CountAsync(s =>
                s.Estado == EstadosDominio.Solicitud.Pendiente || s.Estado == EstadosDominio.Solicitud.Activa, cancelacion),
            donaciones = await _context.Donaciones.CountAsync(cancelacion),
            donacionesDisponibles = await _context.Donaciones.CountAsync(d => d.Estado == EstadosDominio.Donacion.Disponible, cancelacion),
            mascotas = await _context.Mascotas.CountAsync(cancelacion),
            ayudasEnProceso = await _context.Ayudas.CountAsync(a => a.Estado == EstadosDominio.Ayuda.EnProceso, cancelacion),
            reportesPendientes = await _context.ReportesComunitarios.CountAsync(r =>
                r.Estado == EstadosDominio.Reporte.Pendiente || r.Estado == EstadosDominio.Reporte.EnSeguimiento, cancelacion),
            actividadesProximas = await _context.Actividades.CountAsync(a =>
                a.Fecha >= hoy && (a.Estado == EstadosDominio.Actividad.Programada || a.Estado == EstadosDominio.Actividad.EnCurso), cancelacion)
        });
    }

    // GET: api/analitica/reportes?desde=2026-01-01&hasta=2026-12-31
    [HttpGet("reportes")]
    public async Task<IActionResult> ObtenerReportes(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        CancellationToken cancellationToken)
    {
        if (desde.HasValue && hasta.HasValue && desde.Value.Date > hasta.Value.Date)
        {
            return BadRequest(new { mensaje = "La fecha inicial no puede ser posterior a la fecha final." });
        }

        var inicio = desde?.Date;
        var finExclusivo = hasta?.Date.AddDays(1);

        var usuarios = _context.Usuarios.AsNoTracking();
        if (inicio.HasValue)
            usuarios = usuarios.Where(x => x.FechaRegistro >= inicio.Value);
        if (finExclusivo.HasValue)
            usuarios = usuarios.Where(x => x.FechaRegistro < finExclusivo.Value);

        var solicitudes = _context.SolicitudesAyuda.AsNoTracking();
        if (inicio.HasValue)
            solicitudes = solicitudes.Where(x => x.FechaPublicacion >= inicio.Value);
        if (finExclusivo.HasValue)
            solicitudes = solicitudes.Where(x => x.FechaPublicacion < finExclusivo.Value);

        var donaciones = _context.Donaciones.AsNoTracking();
        if (inicio.HasValue)
            donaciones = donaciones.Where(x => x.FechaPublicacion >= inicio.Value);
        if (finExclusivo.HasValue)
            donaciones = donaciones.Where(x => x.FechaPublicacion < finExclusivo.Value);

        var mascotas = _context.Mascotas.AsNoTracking();
        if (inicio.HasValue)
            mascotas = mascotas.Where(x => x.FechaReporte >= inicio.Value);
        if (finExclusivo.HasValue)
            mascotas = mascotas.Where(x => x.FechaReporte < finExclusivo.Value);

        var ofertas = _context.OfertasAyuda.AsNoTracking();
        if (inicio.HasValue)
            ofertas = ofertas.Where(x => x.FechaPublicacion >= inicio.Value);
        if (finExclusivo.HasValue)
            ofertas = ofertas.Where(x => x.FechaPublicacion < finExclusivo.Value);

        var ayudas = _context.Ayudas.AsNoTracking();
        if (inicio.HasValue)
            ayudas = ayudas.Where(x => x.Fecha >= inicio.Value);
        if (finExclusivo.HasValue)
            ayudas = ayudas.Where(x => x.Fecha < finExclusivo.Value);

        var reportes = _context.ReportesComunitarios.AsNoTracking();
        if (inicio.HasValue)
            reportes = reportes.Where(x => x.Fecha >= inicio.Value);
        if (finExclusivo.HasValue)
            reportes = reportes.Where(x => x.Fecha < finExclusivo.Value);

        // 1. Básico: una tabla, agrupación y conteo condicional.
        var usuariosPorRol = (await usuarios
            .GroupBy(x => x.Rol ?? "Sin rol")
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                conDepartamento = g.Count(x => x.Departamento != null)
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(EstadosDominio.Mostrar(x.etiqueta, EstadosDominio.Rol.Todos, "Sin rol"), x.total)
            {
                Extra1 = x.conDepartamento
            })
            .ToList();

        // 2. Básico: agrupación por estado con conteo condicional.
        var solicitudesPorEstado = (await solicitudes
            .GroupBy(x => x.Estado ?? "Sin estado")
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                altaPrioridad = g.Count(x => x.Prioridad == EstadosDominio.Prioridad.Alta)
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(EstadosDominio.Mostrar(x.etiqueta, EstadosDominio.Solicitud.Todos, "Sin estado"), x.total)
            {
                Extra1 = x.altaPrioridad
            })
            .ToList();

        // 3. Intermedio: JOIN con CATEGORIAS y conteos condicionales.
        var solicitudesPorCategoria = (await solicitudes
            .GroupBy(x => x.IdCategoriaNavigation == null ? "Sin categoría" : x.IdCategoriaNavigation.Nombre)
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                abiertas = g.Count(x => x.Estado == EstadosDominio.Solicitud.Pendiente || x.Estado == EstadosDominio.Solicitud.Activa),
                resueltas = g.Count(x => x.Estado == EstadosDominio.Solicitud.Resuelta)
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(x.etiqueta, x.total)
            {
                Extra1 = x.abiertas,
                Extra2 = x.resueltas,
                Porcentaje2 = x.total == 0 ? 0 : Math.Round(x.resueltas * 100.0 / x.total, 1)
            })
            .ToList();

        // 4. Intermedio: conteo condicional y promedio de días (DATEDIFF) hasta la entrega.
        var donacionesPorEstado = (await donaciones
            .GroupBy(x => x.Estado ?? "Sin estado")
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                conBeneficiario = g.Count(x => x.IdUsuarioReceptor != null),
                promedioDias = g.Average(x => (double?)EF.Functions.DateDiffDay(x.FechaPublicacion, x.FechaEntrega))
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(EstadosDominio.Mostrar(x.etiqueta, EstadosDominio.Donacion.Todos, "Sin estado"), x.total)
            {
                Extra1 = x.conBeneficiario,
                Promedio = x.promedioDias.HasValue ? Math.Round(x.promedioDias.Value, 1) : null
            })
            .ToList();

        // 5. Básico: agrupación por estado.
        var mascotasPorEstado = (await mascotas
            .GroupBy(x => x.Estado ?? "Sin estado")
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                conFoto = g.Count(x => x.Foto != null)
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(EstadosDominio.Mostrar(x.etiqueta, EstadosDominio.Mascota.Todos, "Sin estado"), x.total)
            {
                Extra1 = x.conFoto
            })
            .ToList();

        // 6. Intermedio: JOIN con DEPARTAMENTOS (y UBICACIONES para registros históricos) y agrupación doble.
        var solicitudesPorDepartamentoPrioridad = (await solicitudes
            .GroupBy(x => new
            {
                departamento = x.IdDepartamentoNavigation != null
                    ? x.IdDepartamentoNavigation.Nombre
                    : x.IdUbicacionNavigation == null || x.IdUbicacionNavigation.Departamento == null
                        ? "Sin departamento"
                        : x.IdUbicacionNavigation.Departamento,
                prioridad = x.Prioridad ?? "Sin prioridad"
            })
            .Select(g => new
            {
                g.Key.departamento,
                g.Key.prioridad,
                total = g.Count(),
                abiertas = g.Count(x => x.Estado == EstadosDominio.Solicitud.Pendiente || x.Estado == EstadosDominio.Solicitud.Activa)
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(x.departamento, x.total)
            {
                Secundaria = EstadosDominio.Mostrar(x.prioridad, EstadosDominio.Prioridad.Todos, "Sin prioridad"),
                Extra1 = x.abiertas
            })
            .OrderBy(x => x.Etiqueta)
            .ThenBy(x => OrdenPrioridad(x.Secundaria))
            .ToList();

        // 7. Intermedio: agrupación por estado con COUNT(DISTINCT) de categorías.
        var ofertasPorEstado = (await ofertas
            .GroupBy(x => x.Estado ?? "Sin estado")
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                categorias = g.Select(x => x.IdCategoria).Distinct().Count()
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(EstadosDominio.Mostrar(x.etiqueta, EstadosDominio.Oferta.Todos, "Sin estado"), x.total)
            {
                Extra1 = x.categorias
            })
            .ToList();

        // 8. Avanzado: AYUDAS + SOLICITUDES_AYUDA + OFERTAS_AYUDA + DEPARTAMENTOS (LEFT JOIN)
        //    con COUNT(DISTINCT) de solicitudes, personas oferentes y departamentos atendidos.
        var ayudasPorEstado = (await ayudas
            .Select(x => new
            {
                Estado = x.Estado ?? "Sin estado",
                x.IdSolicitud,
                IdOferente = x.IdOfertaNavigation != null ? x.IdOfertaNavigation.IdUsuario : null,
                Departamento = x.IdSolicitudNavigation != null && x.IdSolicitudNavigation.IdDepartamentoNavigation != null
                    ? x.IdSolicitudNavigation.IdDepartamentoNavigation.Nombre
                    : null
            })
            .GroupBy(x => x.Estado)
            .Select(g => new
            {
                etiqueta = g.Key,
                total = g.Count(),
                solicitudes = g.Select(x => x.IdSolicitud).Distinct().Count(),
                oferentes = g.Select(x => x.IdOferente).Distinct().Count(),
                departamentos = g.Select(x => x.Departamento).Distinct().Count()
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(EstadosDominio.Mostrar(x.etiqueta, EstadosDominio.Ayuda.Todos, "Sin estado"), x.total)
            {
                Extra1 = x.solicitudes,
                Extra2 = x.oferentes,
                Extra3 = x.departamentos
            })
            .ToList();

        // 9. Avanzado: JOIN con CATEGORIAS, agrupación doble y promedio de horas de resolución.
        var reportesPorCategoriaEstado = (await reportes
            .GroupBy(x => new
            {
                categoria = x.IdCategoriaNavigation == null ? "Sin categoría" : x.IdCategoriaNavigation.Nombre,
                estado = x.Estado ?? "Sin estado"
            })
            .Select(g => new
            {
                g.Key.categoria,
                g.Key.estado,
                total = g.Count(),
                promedioHoras = g.Average(x => (double?)EF.Functions.DateDiffHour(x.Fecha, x.FechaResolucion))
            })
            .ToListAsync(cancellationToken))
            .Select(x => new FilaReporte(x.categoria, x.total)
            {
                Secundaria = EstadosDominio.Mostrar(x.estado, EstadosDominio.Reporte.Todos, "Sin estado"),
                Promedio = x.promedioHoras.HasValue ? Math.Round(x.promedioHoras.Value / 24.0, 1) : null
            })
            .OrderBy(x => x.Etiqueta)
            .ThenBy(x => x.Secundaria)
            .ToList();

        // 10. Avanzado: ACTIVIDADES + PARTICIPANTES_ACTIVIDAD + UBICACIONES con subconsultas correlacionadas.
        var actividadesQuery = _context.Actividades.AsNoTracking();
        if (desde.HasValue)
        {
            var inicioDia = DateOnly.FromDateTime(desde.Value.Date);
            actividadesQuery = actividadesQuery.Where(x => x.Fecha >= inicioDia);
        }
        if (hasta.HasValue)
        {
            var finDia = DateOnly.FromDateTime(hasta.Value.Date);
            actividadesQuery = actividadesQuery.Where(x => x.Fecha <= finDia);
        }

        var actividadesOcupacion = (await actividadesQuery
            .Select(x => new
            {
                idActividad = x.IdActividad,
                actividad = x.Titulo,
                fecha = x.Fecha,
                estado = x.Estado ?? "Sin estado",
                departamento = x.IdUbicacionNavigation != null ? x.IdUbicacionNavigation.Departamento : null,
                cupos = x.Cupos,
                inscritos = x.ParticipantesActividads.Count(p => p.Estado == null || p.Estado == Inscrito || p.Estado == Asistio),
                asistencias = x.ParticipantesActividads.Count(p => p.Estado == Asistio)
            })
            .OrderBy(x => x.fecha)
            .ThenBy(x => x.actividad)
            .ToListAsync(cancellationToken))
            .Select(x => new
            {
                x.idActividad,
                x.actividad,
                x.fecha,
                estado = EstadosDominio.Mostrar(x.estado, EstadosDominio.Actividad.Todos, "Sin estado"),
                departamento = x.departamento ?? "Sin ubicación",
                x.cupos,
                x.inscritos,
                x.asistencias,
                disponibles = Math.Max(0, x.cupos - x.inscritos),
                ocupacion = x.cupos > 0 ? Math.Round(Math.Min(100.0, x.inscritos * 100.0 / x.cupos), 1) : 0
            })
            .ToList();

        AsignarPorcentajes(usuariosPorRol);
        AsignarPorcentajes(solicitudesPorEstado);
        AsignarPorcentajes(solicitudesPorCategoria);
        AsignarPorcentajes(donacionesPorEstado);
        AsignarPorcentajes(mascotasPorEstado);
        AsignarPorcentajes(solicitudesPorDepartamentoPrioridad);
        AsignarPorcentajes(ofertasPorEstado);
        AsignarPorcentajes(ayudasPorEstado);
        AsignarPorcentajes(reportesPorCategoriaEstado);

        var resumen = new
        {
            usuarios = usuariosPorRol.Sum(x => x.Total),
            solicitudes = solicitudesPorEstado.Sum(x => x.Total),
            donaciones = donacionesPorEstado.Sum(x => x.Total),
            mascotas = mascotasPorEstado.Sum(x => x.Total),
            ofertas = ofertasPorEstado.Sum(x => x.Total),
            ayudas = ayudasPorEstado.Sum(x => x.Total),
            reportesComunitarios = reportesPorCategoriaEstado.Sum(x => x.Total),
            actividades = actividadesOcupacion.Count
        };

        return Ok(new
        {
            generadoEn = DateTime.Now,
            periodo = new { desde = inicio, hasta = hasta?.Date },
            resumen,
            reportes = new
            {
                usuariosPorRol,
                solicitudesPorEstado,
                solicitudesPorCategoria,
                donacionesPorEstado,
                mascotasPorEstado,
                solicitudesPorDepartamentoPrioridad,
                ofertasPorEstado,
                ayudasPorEstado,
                reportesPorCategoriaEstado,
                actividadesOcupacion
            }
        });
    }

    private static int OrdenPrioridad(string? prioridad)
    {
        return prioridad switch
        {
            EstadosDominio.Prioridad.Alta => 0,
            EstadosDominio.Prioridad.Media => 1,
            EstadosDominio.Prioridad.Baja => 2,
            _ => 3
        };
    }

    private static void AsignarPorcentajes(List<FilaReporte> filas)
    {
        var total = filas.Sum(x => x.Total);

        foreach (var fila in filas)
            fila.Porcentaje = total == 0 ? 0 : Math.Round(fila.Total * 100.0 / total, 1);
    }

    public sealed class FilaReporte
    {
        public FilaReporte(string etiqueta, int total)
        {
            Etiqueta = etiqueta;
            Total = total;
        }

        public string Etiqueta { get; }
        public string? Secundaria { get; set; }
        public int Total { get; }
        public double Porcentaje { get; set; }
        public int? Extra1 { get; set; }
        public int? Extra2 { get; set; }
        public int? Extra3 { get; set; }
        public double? Porcentaje2 { get; set; }
        public double? Promedio { get; set; }
    }
}
