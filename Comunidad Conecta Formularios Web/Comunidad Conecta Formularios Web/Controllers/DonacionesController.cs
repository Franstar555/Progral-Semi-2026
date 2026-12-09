using System.ComponentModel.DataAnnotations;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.DTOs.Donaciones;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [Authorize(Roles = "Administrador")]
    [ApiController]
    [Route("api/donaciones")]
    public class DonacionesController : ControllerBase
    {
        private const string Disponible = EstadosDominio.Donacion.Disponible;
        private const string EnProceso = EstadosDominio.Donacion.EnProceso;
        private const string Entregada = EstadosDominio.Donacion.Entregada;

        private readonly ComunidadConectaScaffoldContext _context;

        public DonacionesController(ComunidadConectaScaffoldContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerDonaciones()
        {
            var donaciones = await ConsultaDonaciones()
                .OrderByDescending(d => d.FechaPublicacion)
                .ToListAsync();

            donaciones.ForEach(CompletarRespuesta);

            return Ok(donaciones);
        }

        [HttpGet("puntos-entrega")]
        public async Task<IActionResult> ObtenerPuntosEntrega()
        {
            var ubicaciones = await _context.Ubicaciones
                .AsNoTracking()
                .OrderBy(u => u.Departamento)
                .ThenBy(u => u.Direccion)
                .Select(u => new
                {
                    idUbicacion = u.IdUbicacion,
                    nombre = u.Departamento == null
                        ? u.Direccion
                        : u.Direccion + ", " + u.Departamento
                })
                .ToListAsync();

            return Ok(ubicaciones);
        }

        [HttpGet("beneficiarios")]
        public async Task<IActionResult> ObtenerBeneficiarios()
        {
            var beneficiarios = await _context.Usuarios
                .AsNoTracking()
                .Where(u => u.Rol == "Ciudadano")
                .OrderBy(u => u.Nombres)
                .ThenBy(u => u.Apellidos)
                .Select(u => new
                {
                    idUsuario = u.IdUsuario,
                    nombreCompleto = u.Nombres + " " + u.Apellidos,
                    correo = u.Correo
                })
                .ToListAsync();

            return Ok(beneficiarios);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerDonacion(int id)
        {
            var donacion = await ConsultaDonaciones()
                .FirstOrDefaultAsync(d => d.IdDonacion == id);

            if (donacion == null)
                return NotFound(new { mensaje = "Donación no encontrada." });

            CompletarRespuesta(donacion);

            return Ok(donacion);
        }

        [HttpPost]
        public async Task<IActionResult> CrearDonacion([FromBody] DonacionGuardarDto datos)
        {
            var error = await ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            var donacion = new Donacione
            {
                Titulo = datos.Titulo.Trim(),
                IdCategoria = datos.IdCategoria,
                IdUsuario = datos.IdUsuario,
                IdUbicacion = datos.IdUbicacion is > 0 ? datos.IdUbicacion : null,
                FechaPublicacion = datos.FechaPublicacion ?? DateTime.Now,
                Descripcion = datos.Descripcion.Trim(),
                Estado = Disponible,
                IdUsuarioReceptor = null,
                FechaReserva = null,
                FechaEntrega = null
            };

            _context.Donaciones.Add(donacion);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo registrar la donación. Verifica los datos y sus relaciones." });
            }

            return CreatedAtAction(
                nameof(ObtenerDonacion),
                new { id = donacion.IdDonacion },
                new
                {
                    mensaje = "Donación registrada correctamente.",
                    idDonacion = donacion.IdDonacion
                });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditarDonacion(int id, [FromBody] DonacionGuardarDto datos)
        {
            var existe = await _context.Donaciones
                .AsNoTracking()
                .AnyAsync(d => d.IdDonacion == id);

            if (!existe)
                return NotFound(new { mensaje = "Donación no encontrada." });

            var error = await ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            int? idUbicacion = datos.IdUbicacion is > 0 ? datos.IdUbicacion : null;

            var filasActualizadas = await _context.Donaciones
                .Where(d => d.IdDonacion == id && d.Estado == Disponible && d.IdUsuarioReceptor == null)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(d => d.Titulo, datos.Titulo.Trim())
                    .SetProperty(d => d.IdCategoria, datos.IdCategoria)
                    .SetProperty(d => d.IdUsuario, datos.IdUsuario)
                    .SetProperty(d => d.IdUbicacion, idUbicacion)
                    .SetProperty(d => d.FechaPublicacion, d => datos.FechaPublicacion ?? d.FechaPublicacion)
                    .SetProperty(d => d.Descripcion, datos.Descripcion.Trim()));

            if (filasActualizadas == 0)
                return Conflict(new { mensaje = "Solo se pueden editar donaciones que continúen disponibles." });

            return Ok(new { mensaje = "Donación actualizada correctamente." });
        }

        [HttpPut("{id:int}/asignar")]
        public async Task<IActionResult> AsignarBeneficiario(int id, [FromBody] DonacionAsignarDto datos)
        {
            var donacion = await _context.Donaciones
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.IdDonacion == id);

            if (donacion == null)
                return NotFound(new { mensaje = "Donación no encontrada." });

            if (!EsEstado(donacion.Estado, Disponible) || donacion.IdUsuarioReceptor != null)
                return Conflict(new { mensaje = "La donación ya no está disponible para asignación." });

            if (datos.IdUsuarioReceptor <= 0)
                return BadRequest(new { mensaje = "Selecciona un beneficiario válido." });

            if (donacion.IdUsuario == datos.IdUsuarioReceptor)
                return BadRequest(new { mensaje = "El donante no puede ser el beneficiario de su propia donación." });

            var beneficiario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == datos.IdUsuarioReceptor && u.Rol == "Ciudadano");

            if (beneficiario == null)
                return BadRequest(new { mensaje = "El beneficiario no existe o no tiene rol de Ciudadano." });

            var fechaReserva = DateTime.Now;
            var filasActualizadas = await _context.Donaciones
                .Where(d => d.IdDonacion == id && d.Estado == Disponible && d.IdUsuarioReceptor == null)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(d => d.IdUsuarioReceptor, (int?)beneficiario.IdUsuario)
                    .SetProperty(d => d.FechaReserva, (DateTime?)fechaReserva)
                    .SetProperty(d => d.FechaEntrega, (DateTime?)null)
                    .SetProperty(d => d.Estado, EnProceso));

            if (filasActualizadas == 0)
                return Conflict(new { mensaje = "Otro proceso modificó la donación. Actualiza el listado e inténtalo nuevamente." });

            return Ok(new { mensaje = "Beneficiario asignado correctamente. La donación quedó en proceso." });
        }

        [HttpPut("{id:int}/entregar")]
        public async Task<IActionResult> RegistrarEntrega(int id)
        {
            var existe = await _context.Donaciones
                .AsNoTracking()
                .AnyAsync(d => d.IdDonacion == id);

            if (!existe)
                return NotFound(new { mensaje = "Donación no encontrada." });

            var fechaEntrega = DateTime.Now;
            var filasActualizadas = await _context.Donaciones
                .Where(d => d.IdDonacion == id && d.Estado == EnProceso &&
                            d.IdUsuarioReceptor != null && d.FechaReserva != null &&
                            d.FechaEntrega == null)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(d => d.Estado, Entregada)
                    .SetProperty(d => d.FechaEntrega, (DateTime?)fechaEntrega));

            if (filasActualizadas == 0)
                return Conflict(new { mensaje = "Solo se puede registrar la entrega de una donación asignada y que continúe en proceso." });

            return Ok(new { mensaje = "Entrega registrada correctamente." });
        }

        [HttpPut("{id:int}/liberar")]
        public async Task<IActionResult> LiberarDonacion(int id)
        {
            var existe = await _context.Donaciones
                .AsNoTracking()
                .AnyAsync(d => d.IdDonacion == id);

            if (!existe)
                return NotFound(new { mensaje = "Donación no encontrada." });

            var filasActualizadas = await _context.Donaciones
                .Where(d => d.IdDonacion == id && d.Estado == EnProceso)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(d => d.Estado, Disponible)
                    .SetProperty(d => d.IdUsuarioReceptor, (int?)null)
                    .SetProperty(d => d.FechaReserva, (DateTime?)null)
                    .SetProperty(d => d.FechaEntrega, (DateTime?)null));

            if (filasActualizadas == 0)
                return Conflict(new { mensaje = "Solo se puede liberar una donación que esté en proceso." });

            return Ok(new { mensaje = "La asignación se canceló y la donación volvió a estar disponible." });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarDonacion(int id)
        {
            var existe = await _context.Donaciones
                .AsNoTracking()
                .AnyAsync(d => d.IdDonacion == id);

            if (!existe)
                return NotFound(new { mensaje = "Donación no encontrada." });

            try
            {
                var filasEliminadas = await _context.Donaciones
                    .Where(d => d.IdDonacion == id && d.Estado == Disponible && d.IdUsuarioReceptor == null)
                    .ExecuteDeleteAsync();

                if (filasEliminadas == 0)
                    return Conflict(new { mensaje = "Solo se pueden eliminar donaciones que continúen disponibles." });
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se puede eliminar esta donación porque tiene registros relacionados." });
            }

            return Ok(new { mensaje = "Donación eliminada correctamente." });
        }

        private IQueryable<DonacionRespuestaDto> ConsultaDonaciones()
        {
            return _context.Donaciones
                .AsNoTracking()
                .Select(d => new DonacionRespuestaDto
                {
                    IdDonacion = d.IdDonacion,
                    Titulo = d.Titulo,
                    IdCategoria = d.IdCategoria,
                    NombreCategoria = d.IdCategoriaNavigation != null ? d.IdCategoriaNavigation.Nombre : null,
                    IdUsuario = d.IdUsuario,
                    NombreDonante = d.IdUsuarioNavigation != null
                        ? d.IdUsuarioNavigation.Nombres + " " + d.IdUsuarioNavigation.Apellidos
                        : null,
                    FechaPublicacion = d.FechaPublicacion,
                    Descripcion = d.Descripcion,
                    Estado = d.Estado,
                    IdUsuarioReceptor = d.IdUsuarioReceptor,
                    NombreBeneficiario = d.IdUsuarioReceptorNavigation != null
                        ? d.IdUsuarioReceptorNavigation.Nombres + " " + d.IdUsuarioReceptorNavigation.Apellidos
                        : null,
                    FechaReserva = d.FechaReserva,
                    FechaEntrega = d.FechaEntrega,
                    IdUbicacion = d.IdUbicacion,
                    PuntoEntrega = d.IdUbicacionNavigation != null
                        ? d.IdUbicacionNavigation.Direccion + (d.IdUbicacionNavigation.Departamento != null
                            ? ", " + d.IdUbicacionNavigation.Departamento
                            : "")
                        : null
                });
        }

        private static void CompletarRespuesta(DonacionRespuestaDto donacion)
        {
            donacion.Estado = EstadosDominio.Mostrar(
                donacion.Estado,
                EstadosDominio.Donacion.Todos,
                Disponible);
        }

        private async Task<string?> ValidarDatos(DonacionGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Titulo) || datos.Titulo.Trim().Length < 3)
                return "El título debe tener al menos 3 caracteres.";

            if (datos.Titulo.Trim().Length > 100)
                return "El título no puede superar los 100 caracteres.";

            if (string.IsNullOrWhiteSpace(datos.Descripcion) || datos.Descripcion.Trim().Length < 5)
                return "La descripción debe tener al menos 5 caracteres.";

            if (datos.Descripcion.Trim().Length > 500)
                return "La descripción no puede superar los 500 caracteres.";

            if (datos.IdCategoria == null || !await _context.Categorias.AnyAsync(c =>
                    c.IdCategoria == datos.IdCategoria && c.Estado == true))
                return "Selecciona una categoría activa válida.";

            if (datos.IdUsuario == null || !await _context.Usuarios.AnyAsync(u =>
                    u.IdUsuario == datos.IdUsuario && (u.Rol == "Ciudadano" || u.Rol == "Administrador")))
                return "Selecciona un donante válido.";

            if (datos.IdUbicacion is > 0 &&
                !await _context.Ubicaciones.AnyAsync(u => u.IdUbicacion == datos.IdUbicacion))
                return "El punto de entrega seleccionado no existe.";

            if (datos.FechaPublicacion.HasValue && datos.FechaPublicacion.Value.Date > DateTime.Today)
                return "La fecha de publicación no puede ser posterior a hoy.";

            return null;
        }

        private static bool EsEstado(string? actual, string esperado)
        {
            return string.Equals(actual?.Trim(), esperado, StringComparison.OrdinalIgnoreCase);
        }
    }

    public class DonacionAsignarDto
    {
        [Range(1, int.MaxValue)]
        public int IdUsuarioReceptor { get; set; }
    }
}
