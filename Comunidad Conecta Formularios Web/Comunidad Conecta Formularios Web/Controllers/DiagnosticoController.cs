using Comunidad_Conecta_Formularios_Web.Data;
using Microsoft.AspNetCore.Mvc;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/diagnostico")]
    public class DiagnosticoController : ControllerBase
    {
        private readonly ComunidadConectaContext _context;
        private readonly ILogger<DiagnosticoController> _logger;

        public DiagnosticoController(
            ComunidadConectaContext context,
            ILogger<DiagnosticoController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/diagnostico/base-datos
        // Comprobación de instalación: indica si la aplicación puede conectarse a SQL Server
        // sin revelar detalles internos del servidor.
        [HttpGet("base-datos")]
        public async Task<IActionResult> ProbarBaseDatos(CancellationToken cancelacion)
        {
            try
            {
                var conectado = await _context.Database.CanConnectAsync(cancelacion);

                if (!conectado)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        conectado = false,
                        mensaje = "No fue posible conectarse a SQL Server. Revise la cadena de conexión y que la base exista."
                    });
                }

                return Ok(new
                {
                    conectado = true,
                    mensaje = "Conexión establecida correctamente."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al comprobar la conexión con SQL Server.");

                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    conectado = false,
                    mensaje = "Error al conectar con SQL Server. Consulte el registro de la aplicación."
                });
            }
        }
    }
}
