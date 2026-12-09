using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers;

[ApiController]
[Route("api/ciudadano/coincidencias")]
[Authorize(Roles = "Ciudadano")]
public sealed class CoincidenciasController : ControllerBase
{
    private const int PuntosPorHabilidad = 30;
    private const int MaximoPuntosHabilidades = 60;
    private const int PuntosMismoDepartamento = 25;
    private const int PuntosCategoriaDeMisOfertas = 15;
    private const int PuntosPrioridadAlta = 10;
    private const int PuntosPrioridadMedia = 5;
    private const int MaximoRecomendaciones = 30;
    private const int MaximoSugerenciasGenerales = 10;

    private static readonly HashSet<string> PalabrasGenericas = new(StringComparer.Ordinal)
    {
        "primeros", "primeras", "basico", "basica", "basicos", "basicas", "general", "generales",
        "apoyo", "ayuda", "servicio", "servicios", "trabajo", "trabajos", "manejo", "otros", "otras"
    };

    private static readonly object[] Reglas =
    {
        new { codigo = "R1", descripcion = "Una habilidad de tu perfil aparece en el título, la descripción o la categoría de la solicitud.", puntos = $"+{PuntosPorHabilidad} por habilidad (máximo {MaximoPuntosHabilidades})" },
        new { codigo = "R2", descripcion = "La solicitud está en el mismo departamento registrado en tu perfil.", puntos = $"+{PuntosMismoDepartamento}" },
        new { codigo = "R3", descripcion = "Ya publicaste ofertas de ayuda en la misma categoría.", puntos = $"+{PuntosCategoriaDeMisOfertas}" },
        new { codigo = "R4", descripcion = "Prioridad declarada por quien solicita (Alta o Media).", puntos = $"+{PuntosPrioridadAlta} / +{PuntosPrioridadMedia}" }
    };

    private readonly ComunidadConectaScaffoldContext _context;

    public CoincidenciasController(ComunidadConectaScaffoldContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerOportunidades(CancellationToken cancellationToken)
    {
        var idUsuario = User.ObtenerIdUsuario();

        if (idUsuario == null)
            return Unauthorized(new { mensaje = "No se pudo identificar tu cuenta." });

        var id = idUsuario.Value;

        var usuario = await _context.Usuarios
            .AsNoTracking()
            .Include(x => x.IdHabilidads)
            .FirstOrDefaultAsync(x => x.IdUsuario == id, cancellationToken);

        if (usuario == null)
            return Unauthorized(new { mensaje = "La cuenta autenticada ya no está disponible." });

        var habilidades = usuario.IdHabilidads
            .Select(x => x.NombreHabilidad.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        var raicesPorHabilidad = habilidades
            .Select(h => new { Habilidad = h, Raices = ObtenerRaices(h) })
            .Where(x => x.Raices.Count > 0)
            .ToList();

        var categoriasDeMisOfertas = await _context.OfertasAyuda
            .AsNoTracking()
            .Where(o => o.IdUsuario == id && o.IdCategoria != null)
            .Select(o => o.IdCategoria!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var solicitudes = await _context.SolicitudesAyuda
            .AsNoTracking()
            .Where(x => x.IdUsuario != id &&
                (x.Estado == EstadosDominio.Solicitud.Activa || x.Estado == EstadosDominio.Solicitud.Pendiente) &&
                !x.Ayuda.Any(a => a.Estado == EstadosDominio.Ayuda.EnProceso || a.Estado == EstadosDominio.Ayuda.Finalizada))
            .OrderByDescending(x => x.FechaPublicacion)
            .Take(300)
            .Select(x => new
            {
                x.IdSolicitud,
                x.IdCategoria,
                x.Titulo,
                x.Descripcion,
                x.FechaPublicacion,
                x.Prioridad,
                x.Estado,
                Categoria = x.IdCategoriaNavigation == null ? "Sin categoría" : x.IdCategoriaNavigation.Nombre,
                Departamento = x.IdDepartamentoNavigation != null
                    ? x.IdDepartamentoNavigation.Nombre
                    : x.IdUbicacionNavigation == null ? null : x.IdUbicacionNavigation.Departamento
            })
            .ToListAsync(cancellationToken);

        var departamentoUsuario = TextoNormalizado.Normalizar(usuario.Departamento);

        var evaluadas = solicitudes.Select(solicitud =>
        {
            var prioridad = EstadosDominio.Mostrar(solicitud.Prioridad, EstadosDominio.Prioridad.Todos, EstadosDominio.Prioridad.Media);
            var palabras = ObtenerPalabras($"{solicitud.Titulo} {solicitud.Descripcion} {solicitud.Categoria}");
            var razones = new List<string>();
            var puntosPerfil = 0;

            var habilidadesCoincidentes = raicesPorHabilidad
                .Where(h => h.Raices.Any(raiz => palabras.Any(palabra => palabra.StartsWith(raiz, StringComparison.Ordinal))))
                .Select(h => h.Habilidad)
                .ToList();

            if (habilidadesCoincidentes.Count > 0)
            {
                var puntos = Math.Min(habilidadesCoincidentes.Count * PuntosPorHabilidad, MaximoPuntosHabilidades);
                puntosPerfil += puntos;
                razones.Add($"R1 · Coincide con tu habilidad: {string.Join(", ", habilidadesCoincidentes)} (+{puntos})");
            }

            var departamentoSolicitud = TextoNormalizado.Normalizar(solicitud.Departamento);

            if (departamentoUsuario.Length > 0 && departamentoUsuario == departamentoSolicitud)
            {
                puntosPerfil += PuntosMismoDepartamento;
                razones.Add($"R2 · Está en tu departamento: {solicitud.Departamento} (+{PuntosMismoDepartamento})");
            }

            if (solicitud.IdCategoria.HasValue && categoriasDeMisOfertas.Contains(solicitud.IdCategoria.Value))
            {
                puntosPerfil += PuntosCategoriaDeMisOfertas;
                razones.Add($"R3 · Ya ofreciste ayuda en la categoría {solicitud.Categoria} (+{PuntosCategoriaDeMisOfertas})");
            }

            var puntosPrioridad = prioridad == EstadosDominio.Prioridad.Alta
                ? PuntosPrioridadAlta
                : prioridad == EstadosDominio.Prioridad.Media ? PuntosPrioridadMedia : 0;

            if (puntosPerfil > 0 && puntosPrioridad > 0)
                razones.Add($"R4 · Prioridad {prioridad.ToLowerInvariant()} declarada por quien solicita (+{puntosPrioridad})");

            return new
            {
                solicitud.IdSolicitud,
                solicitud.IdCategoria,
                solicitud.Titulo,
                solicitud.Descripcion,
                solicitud.FechaPublicacion,
                Prioridad = prioridad,
                Estado = EstadosDominio.Mostrar(solicitud.Estado, EstadosDominio.Solicitud.Todos, EstadosDominio.Solicitud.Pendiente),
                solicitud.Categoria,
                Departamento = solicitud.Departamento ?? "Sin departamento",
                Ubicacion = solicitud.Departamento ?? "Zona no especificada",
                Puntuacion = puntosPerfil > 0 ? Math.Min(100, puntosPerfil + puntosPrioridad) : 0,
                EsSugerenciaGeneral = puntosPerfil == 0,
                Razones = razones
            };
        }).ToList();

        var recomendaciones = evaluadas
            .Where(x => !x.EsSugerenciaGeneral)
            .OrderByDescending(x => x.Puntuacion)
            .ThenByDescending(x => x.FechaPublicacion)
            .Take(MaximoRecomendaciones)
            .ToList();

        if (recomendaciones.Count == 0)
        {
            recomendaciones = evaluadas
                .OrderByDescending(x => x.FechaPublicacion)
                .Take(MaximoSugerenciasGenerales)
                .Select(x =>
                {
                    x.Razones.Add("Solicitud abierta reciente. Aún no coincide con tu perfil: agrega habilidades o tu departamento para afinar las recomendaciones.");
                    return x;
                })
                .ToList();
        }

        return Ok(new
        {
            perfil = new
            {
                departamento = usuario.Departamento,
                habilidades
            },
            reglas = Reglas,
            solicitudesAnalizadas = solicitudes.Count,
            total = recomendaciones.Count,
            oportunidades = recomendaciones
        });
    }

    private static List<string> ObtenerRaices(string habilidad)
    {
        return ObtenerPalabras(habilidad)
            .Where(palabra => palabra.Length >= 4 && !PalabrasGenericas.Contains(palabra))
            .Select(palabra => palabra.Length >= 6 ? palabra[..5] : palabra)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static List<string> ObtenerPalabras(string texto)
    {
        var normalizado = TextoNormalizado.Normalizar(texto);
        var separadores = normalizado
            .Select(c => char.IsLetterOrDigit(c) ? c : ' ')
            .ToArray();

        return new string(separadores)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToList();
    }
}
