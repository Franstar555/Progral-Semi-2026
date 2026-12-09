using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.Text;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/mascotas")]
    [Authorize(Roles = "Administrador")]
    public class MascotasController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;
        private readonly IWebHostEnvironment _environment;

        private const long TamanoMaximoFoto = 5 * 1024 * 1024;

        public MascotasController(
            ComunidadConectaScaffoldContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: api/mascotas
        [HttpGet]
        public async Task<IActionResult> ObtenerMascotas()
        {
            var mascotas = await _context.Mascotas
                .AsNoTracking()
                .OrderByDescending(m => m.FechaReporte)
                .Select(m => new MascotaRespuestaDto
                {
                    IdMascota = m.IdMascota,
                    IdUsuario = m.IdUsuario,
                    IdUbicacion = m.IdUbicacion,
                    Nombre = m.Nombre,
                    Tipo = m.Tipo,
                    Raza = m.Raza,
                    Color = m.Color,
                    Descripcion = m.Descripcion,
                    Foto = m.Foto,
                    Estado = m.Estado,
                    FechaReporte = m.FechaReporte,

                    Usuario = m.IdUsuarioNavigation != null
                        ? m.IdUsuarioNavigation.Nombres + " " +
                          m.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Ubicacion = m.IdUbicacionNavigation != null
                        ? m.IdUbicacionNavigation.Direccion + ", " +
                          (m.IdUbicacionNavigation.Departamento ?? "")
                        : "Ubicación no disponible"
                })
                .ToListAsync();

            mascotas.ForEach(m => m.Estado = EstadosDominio.Mostrar(
                m.Estado,
                EstadosDominio.Mascota.Todos,
                EstadosDominio.Mascota.Perdida));

            return Ok(mascotas);
        }

        // GET: api/mascotas/catalogos
        [HttpGet("catalogos")]
        public async Task<IActionResult> ObtenerCatalogos()
        {
            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.Nombres)
                .ThenBy(u => u.Apellidos)
                .Select(u => new
                {
                    idUsuario = u.IdUsuario,
                    nombreCompleto = u.Nombres + " " + u.Apellidos,
                    correo = u.Correo
                })
                .ToListAsync();

            var ubicaciones = await _context.Ubicaciones
                .AsNoTracking()
                .OrderBy(u => u.Departamento)
                .ThenBy(u => u.Direccion)
                .Select(u => new
                {
                    idUbicacion = u.IdUbicacion,
                    direccion = u.Direccion,
                    departamento = u.Departamento,
                    nombre = u.Departamento == null
                        ? u.Direccion
                        : u.Direccion + ", " + u.Departamento
                })
                .ToListAsync();

            return Ok(new
            {
                usuarios,
                ubicaciones
            });
        }

        // GET: api/mascotas/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var mascota = await _context.Mascotas
                .AsNoTracking()
                .Where(m => m.IdMascota == id)
                .Select(m => new MascotaRespuestaDto
                {
                    IdMascota = m.IdMascota,
                    IdUsuario = m.IdUsuario,
                    IdUbicacion = m.IdUbicacion,
                    Nombre = m.Nombre,
                    Tipo = m.Tipo,
                    Raza = m.Raza,
                    Color = m.Color,
                    Descripcion = m.Descripcion,
                    Foto = m.Foto,
                    Estado = m.Estado,
                    FechaReporte = m.FechaReporte,

                    Usuario = m.IdUsuarioNavigation != null
                        ? m.IdUsuarioNavigation.Nombres + " " +
                          m.IdUsuarioNavigation.Apellidos
                        : "Usuario no disponible",

                    Ubicacion = m.IdUbicacionNavigation != null
                        ? m.IdUbicacionNavigation.Direccion + ", " +
                          (m.IdUbicacionNavigation.Departamento ?? "")
                        : "Ubicación no disponible"
                })
                .FirstOrDefaultAsync();

            if (mascota == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte de mascota."
                });
            }

            return Ok(mascota);
        }

        // POST: api/mascotas
        [HttpPost]
        public async Task<IActionResult> CrearMascota(
            [FromBody] MascotaGuardarDto datos)
        {
            var error = await ValidarDatos(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            if (Limpiar(datos.Foto) != null)
            {
                return BadRequest(new
                {
                    mensaje = "La fotografía se agrega mediante la carga de imágenes después de registrar la mascota."
                });
            }

            var mascota = new Mascota
            {
                IdUsuario = datos.IdUsuario,
                IdUbicacion = datos.IdUbicacion,
                Nombre = Limpiar(datos.Nombre),
                Tipo = datos.Tipo.Trim(),
                Raza = Limpiar(datos.Raza),
                Color = Limpiar(datos.Color),
                Descripcion = Limpiar(datos.Descripcion),
                Foto = null,
                Estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Mascota.Todos),
                FechaReporte = datos.FechaReporte ?? DateTime.Now
            };

            _context.Mascotas.Add(mascota);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo registrar la mascota. Verifica los datos enviados."
                });
            }

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = mascota.IdMascota },
                new
                {
                    mensaje = "Reporte de mascota registrado correctamente.",
                    idMascota = mascota.IdMascota
                });
        }

        // PUT: api/mascotas/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarMascota(
            int id,
            [FromBody] MascotaGuardarDto datos)
        {
            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id);

            if (mascota == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte de mascota."
                });
            }

            var error = await ValidarDatos(datos);

            var fotoAnterior = mascota.Foto;

            if (error != null)
                return BadRequest(new { mensaje = error });

            var fotoSolicitada = Limpiar(datos.Foto);

            if (fotoSolicitada != null &&
                !string.Equals(fotoSolicitada, fotoAnterior, StringComparison.Ordinal))
            {
                return BadRequest(new
                {
                    mensaje = "La fotografía solo puede cambiarse mediante la carga de una imagen."
                });
            }

            mascota.IdUsuario = datos.IdUsuario;
            mascota.IdUbicacion = datos.IdUbicacion;
            mascota.Nombre = Limpiar(datos.Nombre);
            mascota.Tipo = datos.Tipo.Trim();
            mascota.Raza = Limpiar(datos.Raza);
            mascota.Color = Limpiar(datos.Color);
            mascota.Descripcion = Limpiar(datos.Descripcion);
            mascota.Foto = fotoSolicitada;
            mascota.Estado = EstadosDominio.Canonico(datos.Estado, EstadosDominio.Mascota.Todos);
            mascota.FechaReporte =
                datos.FechaReporte ?? mascota.FechaReporte;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios del reporte."
                });
            }
            if (!string.Equals(
                fotoAnterior,
                mascota.Foto,
                StringComparison.Ordinal))
            {
                await EliminarFotoMascotaAnteriorAsync(
                    fotoAnterior,
                    id);
            }
            return Ok(new
            {
                mensaje = "Reporte de mascota actualizado correctamente."
            });
        }

        // POST: api/mascotas/1/foto
        [HttpPost("{id:int}/foto")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(5_500_000)]
        [RequestFormLimits(MultipartBodyLengthLimit = 5_500_000)]
        public async Task<IActionResult> SubirFoto(
            int id,
            [FromForm] IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
            {
                return BadRequest(new
                {
                    mensaje = "Selecciona una fotografía."
                });
            }

            if (archivo.Length > TamanoMaximoFoto)
            {
                return BadRequest(new
                {
                    mensaje = "La fotografía no puede superar los 5 MB."
                });
            }

            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id);

            if (mascota == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte de mascota."
                });
            }

            // Leer el archivo en memoria para validar su contenido real.
            using var memoria = new MemoryStream();

            await archivo.CopyToAsync(memoria);

            var firma = memoria.GetBuffer();

            bool esJpeg =
                memoria.Length >= 3 &&
                firma[0] == 0xFF &&
                firma[1] == 0xD8 &&
                firma[2] == 0xFF;

            bool esPng =
                memoria.Length >= 8 &&
                firma[0] == 0x89 &&
                firma[1] == 0x50 &&
                firma[2] == 0x4E &&
                firma[3] == 0x47 &&
                firma[4] == 0x0D &&
                firma[5] == 0x0A &&
                firma[6] == 0x1A &&
                firma[7] == 0x0A;

            bool esWebp =
                memoria.Length >= 12 &&
                Encoding.ASCII.GetString(firma, 0, 4) == "RIFF" &&
                Encoding.ASCII.GetString(firma, 8, 4) == "WEBP";

            string? extension = esJpeg
                ? ".jpg"
                : esPng
                    ? ".png"
                    : esWebp
                        ? ".webp"
                        : null;

            if (extension == null)
            {
                return BadRequest(new
                {
                    mensaje = "El archivo no es una imagen JPG, PNG o WEBP válida."
                });
            }

            string directorio = ObtenerDirectorioFotos();

            Directory.CreateDirectory(directorio);

            // Nombre aleatorio para evitar colisiones y nombres manipulados.
            string nombreArchivo =
                $"{Guid.NewGuid():N}{extension}";

            string rutaFisica =
                Path.Combine(directorio, nombreArchivo);

            memoria.Position = 0;

            await using (var destino = new FileStream(
                rutaFisica,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true))
            {
                await memoria.CopyToAsync(destino);
            }

            string? fotoAnterior = mascota.Foto;

            mascota.Foto =
                $"/uploads/mascotas/{nombreArchivo}";

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (System.IO.File.Exists(rutaFisica))
                {
                    System.IO.File.Delete(rutaFisica);
                }

                return Conflict(new
                {
                    mensaje = "La fotografía se guardó en el servidor, pero no se pudo actualizar el registro."
                });
            }

            // Eliminar la fotografía anterior únicamente si era una carga local
            // y ningún otro reporte la utiliza.
            await EliminarFotoMascotaAnteriorAsync(
                fotoAnterior,
                id);

            return Ok(new
            {
                mensaje = "Fotografía de mascota subida correctamente.",
                foto = mascota.Foto
            });
        }

        private string ObtenerDirectorioFotos()
        {
            string raizWeb = _environment.WebRootPath
                ?? Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");

            return Path.Combine(
                raizWeb,
                "uploads",
                "mascotas");
        }

        private async Task EliminarFotoMascotaAnteriorAsync(
            string? ruta,
            int idMascota)
        {
            const string prefijo = "/uploads/mascotas/";

            if (string.IsNullOrWhiteSpace(ruta) ||
                !ruta.StartsWith(
                    prefijo,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string nombreArchivo = ruta.Substring(prefijo.Length);

            // Evitar rutas que puedan salir del directorio de imágenes.
            if (string.IsNullOrWhiteSpace(nombreArchivo) ||
                Path.GetFileName(nombreArchivo) != nombreArchivo)
            {
                return;
            }

            bool sigueEnUso = await _context.Mascotas.AnyAsync(
                m => m.IdMascota != idMascota &&
                     m.Foto == ruta);

            if (sigueEnUso)
            {
                return;
            }

            string rutaFisica = Path.Combine(
                ObtenerDirectorioFotos(),
                nombreArchivo);

            try
            {
                if (System.IO.File.Exists(rutaFisica))
                {
                    System.IO.File.Delete(rutaFisica);
                }
            }
            catch (IOException ex)
            {
                // La actualización del registro ya se guardó.
                // Se registra el problema para poder limpiar el archivo después.
                Console.Error.WriteLine(
                    $"No se pudo eliminar la fotografía anterior: {ex.Message}");
            }
        }

        // DELETE: api/mascotas/1
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarMascota(int id)
        {
            var mascota = await _context.Mascotas
                .FirstOrDefaultAsync(m => m.IdMascota == id);

            if (mascota == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el reporte de mascota."
                });
            }

            var fotoEliminada = mascota.Foto;

            _context.Mascotas.Remove(mascota);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo eliminar el reporte porque existen registros relacionados."
                });
            }

            await EliminarFotoMascotaAnteriorAsync(fotoEliminada, id);

            return Ok(new
            {
                mensaje = "Reporte de mascota eliminado correctamente."
            });
        }

        // VALIDACIONES
        private async Task<string?> ValidarDatos(
            MascotaGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Tipo))
                return "El tipo de mascota es obligatorio.";

            if (EstadosDominio.Canonico(datos.Estado, EstadosDominio.Mascota.Todos) == null)
                return "El estado del reporte no es válido.";

            if (datos.FechaReporte.HasValue && datos.FechaReporte.Value.Date > DateTime.Today)
                return "La fecha del reporte no puede ser posterior a hoy.";

            if (datos.IdUsuario.HasValue &&
                !await _context.Usuarios.AnyAsync(
                    u => u.IdUsuario == datos.IdUsuario.Value))
            {
                return "El usuario seleccionado no existe.";
            }

            if (datos.IdUbicacion.HasValue &&
                !await _context.Ubicaciones.AnyAsync(
                    u => u.IdUbicacion == datos.IdUbicacion.Value))
            {
                return "La ubicación seleccionada no existe.";
            }

            return null;
        }

        private static string? Limpiar(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? null
                : valor.Trim();
        }
    }

    // DTO PARA CREAR Y ACTUALIZAR
    public class MascotaGuardarDto
    {
        public int? IdUsuario { get; set; }

        public int? IdUbicacion { get; set; }

        [StringLength(50)]
        public string? Nombre { get; set; }

        [Required]
        [StringLength(30)]
        public string Tipo { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Raza { get; set; }

        [StringLength(50)]
        public string? Color { get; set; }

        [StringLength(500)]
        public string? Descripcion { get; set; }

        [StringLength(255)]
        public string? Foto { get; set; }

        [Required]
        [StringLength(20)]
        public string Estado { get; set; } = string.Empty;

        public DateTime? FechaReporte { get; set; }
    }

    // DTO DE RESPUESTA
    public class MascotaRespuestaDto
    {
        public int IdMascota { get; set; }

        public int? IdUsuario { get; set; }

        public int? IdUbicacion { get; set; }

        public string? Nombre { get; set; }

        public string Tipo { get; set; } = string.Empty;

        public string? Raza { get; set; }

        public string? Color { get; set; }

        public string? Descripcion { get; set; }

        public string? Foto { get; set; }

        public string? Estado { get; set; }

        public DateTime? FechaReporte { get; set; }

        public string Usuario { get; set; } = string.Empty;

        public string Ubicacion { get; set; } = string.Empty;
    }
}
