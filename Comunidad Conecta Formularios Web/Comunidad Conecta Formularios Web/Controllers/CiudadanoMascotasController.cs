using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/ciudadano/mascotas")]
    [Authorize(Roles = "Ciudadano")]
    public class CiudadanoMascotasController : ControllerBase
    {
        private const long MaximoFotoBytes = 5 * 1024 * 1024;
        private readonly ComunidadConectaScaffoldContext _context;
        private readonly IWebHostEnvironment _environment;

        public CiudadanoMascotasController(
            ComunidadConectaScaffoldContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Muestra los avisos públicos sin exponer correo ni teléfono del propietario.
        [HttpGet]
        public async Task<IActionResult> ObtenerReportes()
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var mascotas = await _context.Mascotas
                .AsNoTracking()
                .Where(m => m.Estado == "Perdida" || m.Estado == "Encontrada" || m.Estado == "En adopción")
                .OrderByDescending(m => m.FechaReporte)
                .Select(m => new MascotaCiudadanaDto
                {
                    IdMascota = m.IdMascota,
                    Nombre = m.Nombre,
                    Tipo = m.Tipo,
                    Raza = m.Raza,
                    Color = m.Color,
                    Descripcion = m.Descripcion,
                    Foto = m.Foto,
                    Estado = m.Estado ?? "Perdida",
                    FechaReporte = m.FechaReporte,
                    EsPropietario = m.IdUsuario == idUsuario
                })
                .ToListAsync();

            mascotas.ForEach(m => m.Estado = EstadosDominio.Mostrar(
                m.Estado,
                EstadosDominio.Mascota.Todos,
                EstadosDominio.Mascota.Perdida));

            return Ok(mascotas);
        }

        [HttpPost]
        public async Task<IActionResult> CrearReporte([FromBody] MascotaCiudadanaGuardarDto datos)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var error = ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            var existeUsuario = await _context.Usuarios.AnyAsync(u => u.IdUsuario == idUsuario);
            if (!existeUsuario) return Unauthorized(new { mensaje = "La cuenta autenticada ya no existe." });

            var mascota = new Mascota
            {
                IdUsuario = idUsuario,
                IdUbicacion = null,
                Nombre = Limpiar(datos.Nombre),
                Tipo = datos.Tipo.Trim(),
                Raza = Limpiar(datos.Raza),
                Color = Limpiar(datos.Color),
                Descripcion = Limpiar(datos.Descripcion),
                Foto = null,
                Estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Mascota.Todos) ?? EstadosDominio.Mascota.Perdida,
                FechaReporte = DateTime.Now
            };

            _context.Mascotas.Add(mascota);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo publicar el reporte de mascota." });
            }

            return StatusCode(StatusCodes.Status201Created, new
            {
                mensaje = "El reporte de mascota se publicó correctamente.",
                idMascota = mascota.IdMascota
            });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarReporte(int id, [FromBody] MascotaCiudadanaGuardarDto datos)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id && m.IdUsuario == idUsuario);

            if (mascota == null) return NotFound(new { mensaje = "No se encontró tu reporte." });

            var error = ValidarDatos(datos);
            if (error != null) return BadRequest(new { mensaje = error });

            mascota.Nombre = Limpiar(datos.Nombre);
            mascota.Tipo = datos.Tipo.Trim();
            mascota.Raza = Limpiar(datos.Raza);
            mascota.Color = Limpiar(datos.Color);
            mascota.Descripcion = Limpiar(datos.Descripcion);
            mascota.Estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Mascota.Todos) ?? mascota.Estado;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudieron guardar los cambios del reporte." });
            }

            return Ok(new { mensaje = "Tu reporte se actualizó correctamente." });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarReporte(int id)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id && m.IdUsuario == idUsuario);

            if (mascota == null) return NotFound(new { mensaje = "No se encontró tu reporte." });

            var fotoAnterior = mascota.Foto;
            _context.Mascotas.Remove(mascota);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo eliminar el reporte porque tiene registros relacionados." });
            }

            await EliminarFotoSiNoEstaEnUsoAsync(fotoAnterior);
            return Ok(new { mensaje = "Tu reporte se eliminó correctamente." });
        }

        [HttpPost("{id:int}/foto")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(5_500_000)]
        [RequestFormLimits(MultipartBodyLengthLimit = 5_500_000)]
        public async Task<IActionResult> SubirFoto(int id, [FromForm] IFormFile? archivo)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id && m.IdUsuario == idUsuario);

            if (mascota == null) return NotFound(new { mensaje = "No se encontró tu reporte." });
            if (archivo == null || archivo.Length == 0) return BadRequest(new { mensaje = "Selecciona una imagen." });
            if (archivo.Length > MaximoFotoBytes) return BadRequest(new { mensaje = "La imagen no puede superar los 5 MB." });

            var extension = await ObtenerExtensionImagenAsync(archivo);
            if (extension == null) return BadRequest(new { mensaje = "Solo se permiten imágenes JPG, PNG o WEBP válidas." });

            var directorio = Path.Combine(_environment.WebRootPath, "uploads", "mascotas");
            Directory.CreateDirectory(directorio);

            var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(directorio, nombreArchivo);
            var rutaPublica = $"/uploads/mascotas/{nombreArchivo}";

            try
            {
                await using (var flujo = new FileStream(rutaCompleta, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    await archivo.CopyToAsync(flujo);

                var fotoAnterior = mascota.Foto;
                mascota.Foto = rutaPublica;
                await _context.SaveChangesAsync();
                await EliminarFotoSiNoEstaEnUsoAsync(fotoAnterior, id);
            }
            catch (DbUpdateException)
            {
                if (System.IO.File.Exists(rutaCompleta)) System.IO.File.Delete(rutaCompleta);
                return Conflict(new { mensaje = "No se pudo guardar la fotografía." });
            }
            catch
            {
                if (System.IO.File.Exists(rutaCompleta)) System.IO.File.Delete(rutaCompleta);
                throw;
            }

            return Ok(new { mensaje = "Fotografía actualizada correctamente.", foto = rutaPublica });
        }

        [HttpDelete("{id:int}/foto")]
        public async Task<IActionResult> EliminarFoto(int id)
        {
            if (!ObtenerIdUsuario(out int idUsuario)) return Unauthorized();

            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id && m.IdUsuario == idUsuario);

            if (mascota == null) return NotFound(new { mensaje = "No se encontró tu reporte." });
            var fotoAnterior = mascota.Foto;
            mascota.Foto = null;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo quitar la fotografía." });
            }

            await EliminarFotoSiNoEstaEnUsoAsync(fotoAnterior, id);

            return Ok(new { mensaje = "Fotografía eliminada correctamente." });
        }

        private bool ObtenerIdUsuario(out int idUsuario)
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(valor, out idUsuario) && idUsuario > 0;
        }

        private static string? ValidarDatos(MascotaCiudadanaGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Tipo)) return "Indica el tipo de mascota.";
            if (datos.Tipo.Trim().Length > 30) return "El tipo no puede superar los 30 caracteres.";
            if (datos.Nombre?.Trim().Length > 50) return "El nombre no puede superar los 50 caracteres.";
            if (datos.Raza?.Trim().Length > 50) return "La raza no puede superar los 50 caracteres.";
            if (datos.Color?.Trim().Length > 50) return "El color no puede superar los 50 caracteres.";
            if (datos.Descripcion?.Trim().Length > 500) return "La descripción no puede superar los 500 caracteres.";

            if (!string.IsNullOrWhiteSpace(datos.Estado) &&
                EstadosDominio.Canonico(datos.Estado, EstadosDominio.Mascota.Todos) == null)
            {
                return "Selecciona un estado válido.";
            }

            return null;
        }

        private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static async Task<string?> ObtenerExtensionImagenAsync(IFormFile archivo)
        {
            await using var stream = archivo.OpenReadStream();
            var encabezado = new byte[12];
            var leidos = await stream.ReadAsync(encabezado.AsMemory(0, encabezado.Length));

            if (leidos >= 3 && encabezado[0] == 0xFF && encabezado[1] == 0xD8 && encabezado[2] == 0xFF) return ".jpg";
            if (leidos >= 8 && encabezado.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
            if (leidos >= 12 && encabezado[0] == 0x52 && encabezado[1] == 0x49 && encabezado[2] == 0x46 && encabezado[3] == 0x46 &&
                encabezado[8] == 0x57 && encabezado[9] == 0x45 && encabezado[10] == 0x42 && encabezado[11] == 0x50) return ".webp";
            return null;
        }

        private bool EsFotoLocal(string? ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return false;
            if (!ruta.StartsWith("/uploads/mascotas/", StringComparison.OrdinalIgnoreCase)) return false;
            var nombre = ruta["/uploads/mascotas/".Length..];
            return !string.IsNullOrWhiteSpace(nombre) && Path.GetFileName(nombre) == nombre;
        }

        private async Task EliminarFotoSiNoEstaEnUsoAsync(string? ruta, int? excluirId = null)
        {
            if (!EsFotoLocal(ruta)) return;

            bool sigueEnUso = await _context.Mascotas.AnyAsync(m =>
                m.Foto == ruta && (!excluirId.HasValue || m.IdMascota != excluirId.Value));
            if (sigueEnUso) return;

            var nombre = ruta!["/uploads/mascotas/".Length..];
            var rutaArchivo = Path.Combine(_environment.WebRootPath, "uploads", "mascotas", nombre);
            if (System.IO.File.Exists(rutaArchivo)) System.IO.File.Delete(rutaArchivo);
        }
    }

    public class MascotaCiudadanaGuardarDto
    {
        [StringLength(50)] public string? Nombre { get; set; }
        [Required, StringLength(30)] public string Tipo { get; set; } = string.Empty;
        [StringLength(50)] public string? Raza { get; set; }
        [StringLength(50)] public string? Color { get; set; }
        [StringLength(500)] public string? Descripcion { get; set; }
        [StringLength(20)] public string? Estado { get; set; }
    }

    public class MascotaCiudadanaDto
    {
        public int IdMascota { get; set; }
        public string? Nombre { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string? Raza { get; set; }
        public string? Color { get; set; }
        public string? Descripcion { get; set; }
        public string? Foto { get; set; }
        public string Estado { get; set; } = "Perdida";
        public DateTime? FechaReporte { get; set; }
        public bool EsPropietario { get; set; }
    }
}
