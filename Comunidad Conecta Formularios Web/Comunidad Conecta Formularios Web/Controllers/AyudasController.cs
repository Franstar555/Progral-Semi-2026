using System.ComponentModel.DataAnnotations;
using System.Data;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/ayudas")]
    [Authorize(Roles = "Administrador")]
    public class AyudasController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;

        public AyudasController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerAyudas()
        {
            var ayudas = await ConsultaRespuesta()
                .OrderByDescending(a => a.Fecha)
                .ThenByDescending(a => a.IdAyuda)
                .ToListAsync();

            ayudas.ForEach(CompletarRespuesta);

            return Ok(ayudas);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var ayuda = await ConsultaRespuesta()
                .FirstOrDefaultAsync(a => a.IdAyuda == id);

            if (ayuda == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el registro de ayuda."
                });
            }

            CompletarRespuesta(ayuda);

            return Ok(ayuda);
        }

        [HttpGet("catalogos")]
        public async Task<IActionResult> ObtenerCatalogos()
        {
            var solicitudes = await _context.SolicitudesAyuda
                .AsNoTracking()
                .Where(s =>
                    s.Estado == EstadosDominio.Solicitud.Activa ||
                    s.Estado == EstadosDominio.Solicitud.Pendiente)
                .Where(s => !s.Ayuda.Any(a =>
                    a.Estado == EstadosDominio.Ayuda.EnProceso ||
                    a.Estado == EstadosDominio.Ayuda.Finalizada))
                .OrderByDescending(s => s.FechaPublicacion)
                .Select(s => new
                {
                    idSolicitud = s.IdSolicitud,
                    idUsuario = s.IdUsuario,
                    idCategoria = s.IdCategoria,
                    titulo = s.Titulo,
                    estado = s.Estado,
                    prioridad = s.Prioridad,
                    categoria = s.IdCategoriaNavigation != null ? s.IdCategoriaNavigation.Nombre : "Sin categoría",
                    departamento = s.IdDepartamentoNavigation != null ? s.IdDepartamentoNavigation.Nombre : "Sin departamento",
                    solicitante = s.IdUsuarioNavigation != null
                        ? s.IdUsuarioNavigation.Nombres + " " + s.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible"
                })
                .ToListAsync();

            var ofertas = await _context.OfertasAyuda
                .AsNoTracking()
                .Where(o => o.Estado == EstadosDominio.Oferta.Disponible)
                .Where(o => !o.Ayuda.Any(a =>
                    a.Estado == EstadosDominio.Ayuda.EnProceso ||
                    a.Estado == EstadosDominio.Ayuda.Finalizada))
                .OrderBy(o => o.Titulo)
                .Select(o => new
                {
                    idOferta = o.IdOferta,
                    idUsuario = o.IdUsuario,
                    idCategoria = o.IdCategoria,
                    titulo = o.Titulo,
                    estado = o.Estado,
                    categoria = o.IdCategoriaNavigation != null ? o.IdCategoriaNavigation.Nombre : "Sin categoría",
                    oferente = o.IdUsuarioNavigation != null
                        ? o.IdUsuarioNavigation.Nombres + " " + o.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible"
                })
                .ToListAsync();

            return Ok(new
            {
                solicitudes,
                ofertas
            });
        }

        [HttpPost]
        public async Task<IActionResult> CrearAyuda([FromBody] AyudaCrearDto datos)
        {
            if (datos.IdSolicitud <= 0 || datos.IdOferta <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "Selecciona una solicitud y una oferta válidas."
                });
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                var solicitud = await _context.SolicitudesAyuda
                    .FirstOrDefaultAsync(s => s.IdSolicitud == datos.IdSolicitud);

                if (solicitud == null)
                {
                    return NotFound(new
                    {
                        mensaje = "La solicitud seleccionada no existe."
                    });
                }

                if (!EstadosDominio.Es(solicitud.Estado, EstadosDominio.Solicitud.Activa) &&
                    !EstadosDominio.Es(solicitud.Estado, EstadosDominio.Solicitud.Pendiente))
                {
                    return Conflict(new
                    {
                        mensaje = "Solo se pueden asignar ayudas a solicitudes pendientes o activas."
                    });
                }

                var oferta = await _context.OfertasAyuda
                    .FirstOrDefaultAsync(o => o.IdOferta == datos.IdOferta);

                if (oferta == null)
                {
                    return NotFound(new
                    {
                        mensaje = "La oferta seleccionada no existe."
                    });
                }

                if (!EstadosDominio.Es(oferta.Estado, EstadosDominio.Oferta.Disponible))
                {
                    return Conflict(new
                    {
                        mensaje = "Solo se pueden utilizar ofertas que estén disponibles."
                    });
                }

                if (solicitud.IdUsuario.HasValue &&
                    oferta.IdUsuario.HasValue &&
                    solicitud.IdUsuario.Value == oferta.IdUsuario.Value)
                {
                    return Conflict(new
                    {
                        mensaje = "La oferta pertenece a la misma persona que publicó la solicitud. Selecciona la oferta de otra persona."
                    });
                }

                var estadosSolicitud = await _context.Ayudas
                    .Where(a => a.IdSolicitud == datos.IdSolicitud)
                    .Select(a => a.Estado)
                    .ToListAsync();

                if (estadosSolicitud.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.EnProceso)))
                {
                    return Conflict(new
                    {
                        mensaje = "La solicitud ya tiene una ayuda en proceso."
                    });
                }

                if (estadosSolicitud.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.Finalizada)))
                {
                    return Conflict(new
                    {
                        mensaje = "La solicitud ya fue atendida mediante una ayuda finalizada."
                    });
                }

                var estadosOferta = await _context.Ayudas
                    .Where(a => a.IdOferta == datos.IdOferta)
                    .Select(a => a.Estado)
                    .ToListAsync();

                if (estadosOferta.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.EnProceso)))
                {
                    return Conflict(new
                    {
                        mensaje = "La oferta ya está comprometida con otra ayuda."
                    });
                }

                if (estadosOferta.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.Finalizada)))
                {
                    return Conflict(new
                    {
                        mensaje = "La oferta ya fue utilizada en una ayuda finalizada."
                    });
                }

                var ayuda = new Ayuda
                {
                    IdSolicitud = datos.IdSolicitud,
                    IdOferta = datos.IdOferta,
                    Fecha = DateTime.Now,
                    Estado = EstadosDominio.Ayuda.EnProceso
                };

                _context.Ayudas.Add(ayuda);

                await _context.SaveChangesAsync();

                await SincronizarEstadoSolicitud(solicitud);
                await SincronizarEstadoOferta(oferta);

                await _context.SaveChangesAsync();

                await transaccion.CommitAsync();

                var respuesta = await ConsultaRespuesta()
                    .FirstAsync(a => a.IdAyuda == ayuda.IdAyuda);

                CompletarRespuesta(respuesta);

                return CreatedAtAction(
                    nameof(ObtenerPorId),
                    new { id = ayuda.IdAyuda },
                    respuesta);
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync();

                return Conflict(new
                {
                    mensaje = "No se pudo registrar la ayuda. Se revirtieron los cambios."
                });
            }
        }

        [HttpPut("{id:int}/estado")]
        public async Task<IActionResult> ActualizarEstado(int id, [FromBody] AyudaEstadoDto datos)
        {
            var nuevoEstado = EstadosDominio.Canonico(datos.Estado, new[]
            {
                EstadosDominio.Ayuda.Finalizada,
                EstadosDominio.Ayuda.Cancelada
            });

            if (nuevoEstado == null)
            {
                return BadRequest(new
                {
                    mensaje = "Solo se permite finalizar o cancelar una ayuda en proceso."
                });
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                var ayuda = await _context.Ayudas
                    .FirstOrDefaultAsync(a => a.IdAyuda == id);

                if (ayuda == null)
                {
                    return NotFound(new
                    {
                        mensaje = "No se encontró el registro de ayuda."
                    });
                }

                if (!EstadosDominio.Es(ayuda.Estado, EstadosDominio.Ayuda.EnProceso))
                {
                    return Conflict(new
                    {
                        mensaje = "Solo se pueden modificar ayudas que estén en proceso."
                    });
                }

                var solicitud = ayuda.IdSolicitud.HasValue
                    ? await _context.SolicitudesAyuda.FirstOrDefaultAsync(s => s.IdSolicitud == ayuda.IdSolicitud.Value)
                    : null;

                var oferta = ayuda.IdOferta.HasValue
                    ? await _context.OfertasAyuda.FirstOrDefaultAsync(o => o.IdOferta == ayuda.IdOferta.Value)
                    : null;

                if (ayuda.IdSolicitud.HasValue && solicitud == null)
                {
                    return Conflict(new
                    {
                        mensaje = "La solicitud relacionada ya no existe."
                    });
                }

                if (ayuda.IdOferta.HasValue && oferta == null)
                {
                    return Conflict(new
                    {
                        mensaje = "La oferta relacionada ya no existe."
                    });
                }

                ayuda.Estado = nuevoEstado;

                await _context.SaveChangesAsync();

                if (solicitud != null)
                    await SincronizarEstadoSolicitud(solicitud);

                if (oferta != null)
                    await SincronizarEstadoOferta(oferta);

                await _context.SaveChangesAsync();

                await transaccion.CommitAsync();

                return Ok(new
                {
                    mensaje = nuevoEstado == EstadosDominio.Ayuda.Finalizada
                        ? "La ayuda se finalizó. La solicitud quedó Resuelta y la oferta Finalizada."
                        : "La ayuda se canceló. La solicitud y la oferta vuelven a estar disponibles.",
                    idAyuda = ayuda.IdAyuda,
                    estadoAyuda = ayuda.Estado,
                    idSolicitud = ayuda.IdSolicitud,
                    estadoSolicitud = solicitud?.Estado,
                    idOferta = ayuda.IdOferta,
                    estadoOferta = oferta?.Estado
                });
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync();

                return Conflict(new
                {
                    mensaje = "No se pudo actualizar el estado. Se revirtieron los cambios."
                });
            }
        }

        [HttpPut("ofertas/{idOferta:int}/finalizar")]
        public async Task<IActionResult> FinalizarOferta(int idOferta)
        {
            await using var transaccion =
                await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                var oferta = await _context.OfertasAyuda
                    .FirstOrDefaultAsync(o => o.IdOferta == idOferta);

                if (oferta == null)
                {
                    return NotFound(new
                    {
                        mensaje = "No se encontró la oferta."
                    });
                }

                var tieneAyudasActivas = await _context.Ayudas.AnyAsync(a =>
                    a.IdOferta == idOferta &&
                    a.Estado == EstadosDominio.Ayuda.EnProceso);

                if (tieneAyudasActivas)
                {
                    return Conflict(new
                    {
                        mensaje = "No se puede finalizar la oferta porque tiene ayudas en proceso."
                    });
                }

                if (EstadosDominio.Es(oferta.Estado, EstadosDominio.Oferta.Finalizada))
                {
                    return Conflict(new
                    {
                        mensaje = "La oferta ya está finalizada."
                    });
                }

                oferta.Estado = EstadosDominio.Oferta.Finalizada;

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();

                return Ok(new
                {
                    mensaje = "Oferta finalizada correctamente.",
                    idOferta = oferta.IdOferta,
                    estado = oferta.Estado
                });
            }
            catch (DbUpdateException)
            {
                await transaccion.RollbackAsync();

                return Conflict(new
                {
                    mensaje = "No se pudo finalizar la oferta."
                });
            }
        }

        private async Task SincronizarEstadoSolicitud(SolicitudesAyudum solicitud)
        {
            var estadosAyudas = await _context.Ayudas
                .Where(a => a.IdSolicitud == solicitud.IdSolicitud)
                .Select(a => a.Estado)
                .ToListAsync();

            if (estadosAyudas.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.EnProceso)))
                solicitud.Estado = EstadosDominio.Solicitud.EnProceso;
            else if (estadosAyudas.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.Finalizada)))
                solicitud.Estado = EstadosDominio.Solicitud.Resuelta;
            else
                solicitud.Estado = EstadosDominio.Solicitud.Activa;
        }

        private async Task SincronizarEstadoOferta(OfertasAyudum oferta)
        {
            var estadosAyudas = await _context.Ayudas
                .Where(a => a.IdOferta == oferta.IdOferta)
                .Select(a => a.Estado)
                .ToListAsync();

            if (estadosAyudas.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.EnProceso)))
                oferta.Estado = EstadosDominio.Oferta.EnProceso;
            else if (estadosAyudas.Any(estado => EstadosDominio.Es(estado, EstadosDominio.Ayuda.Finalizada)) ||
                     EstadosDominio.Es(oferta.Estado, EstadosDominio.Oferta.Finalizada))
                oferta.Estado = EstadosDominio.Oferta.Finalizada;
            else
                oferta.Estado = EstadosDominio.Oferta.Disponible;
        }

        private IQueryable<AyudaRespuestaDto> ConsultaRespuesta()
        {
            return _context.Ayudas
                .AsNoTracking()
                .Select(a => new AyudaRespuestaDto
                {
                    IdAyuda = a.IdAyuda,
                    IdSolicitud = a.IdSolicitud,
                    IdOferta = a.IdOferta,
                    Fecha = a.Fecha,
                    Estado = a.Estado,

                    Solicitud = a.IdSolicitudNavigation != null
                        ? a.IdSolicitudNavigation.Titulo
                        : "Sin solicitud",

                    Oferta = a.IdOfertaNavigation != null
                        ? a.IdOfertaNavigation.Titulo
                        : "Sin oferta",

                    Solicitante = a.IdSolicitudNavigation != null && a.IdSolicitudNavigation.IdUsuarioNavigation != null
                        ? a.IdSolicitudNavigation.IdUsuarioNavigation.Nombres + " " + a.IdSolicitudNavigation.IdUsuarioNavigation.Apellidos
                        : "No disponible",

                    Oferente = a.IdOfertaNavigation != null && a.IdOfertaNavigation.IdUsuarioNavigation != null
                        ? a.IdOfertaNavigation.IdUsuarioNavigation.Nombres + " " + a.IdOfertaNavigation.IdUsuarioNavigation.Apellidos
                        : "No disponible",

                    Categoria = a.IdSolicitudNavigation != null && a.IdSolicitudNavigation.IdCategoriaNavigation != null
                        ? a.IdSolicitudNavigation.IdCategoriaNavigation.Nombre
                        : "Sin categoría",

                    Departamento = a.IdSolicitudNavigation != null && a.IdSolicitudNavigation.IdDepartamentoNavigation != null
                        ? a.IdSolicitudNavigation.IdDepartamentoNavigation.Nombre
                        : "Sin departamento",

                    Prioridad = a.IdSolicitudNavigation != null
                        ? a.IdSolicitudNavigation.Prioridad
                        : null
                });
        }

        private static void CompletarRespuesta(AyudaRespuestaDto ayuda)
        {
            ayuda.Estado = EstadosDominio.Mostrar(ayuda.Estado, EstadosDominio.Ayuda.Todos, EstadosDominio.Ayuda.EnProceso);
            ayuda.Prioridad = EstadosDominio.Mostrar(ayuda.Prioridad, EstadosDominio.Prioridad.Todos, EstadosDominio.Prioridad.Media);
        }
    }

    public class AyudaCrearDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una solicitud.")]
        public int IdSolicitud { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una oferta.")]
        public int IdOferta { get; set; }
    }

    public class AyudaEstadoDto
    {
        [Required(ErrorMessage = "Debes seleccionar un estado.")]
        [StringLength(20)]
        public string Estado { get; set; } = string.Empty;
    }

    public class AyudaRespuestaDto
    {
        public int IdAyuda { get; set; }

        public int? IdSolicitud { get; set; }

        public int? IdOferta { get; set; }

        public DateTime? Fecha { get; set; }

        public string? Estado { get; set; }

        public string Solicitud { get; set; } = string.Empty;

        public string Oferta { get; set; } = string.Empty;

        public string Solicitante { get; set; } = string.Empty;

        public string Oferente { get; set; } = string.Empty;

        public string Categoria { get; set; } = string.Empty;

        public string Departamento { get; set; } = string.Empty;

        public string? Prioridad { get; set; }
    }
}
