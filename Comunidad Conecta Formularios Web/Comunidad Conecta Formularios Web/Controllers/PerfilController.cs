using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.Text;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/perfil")]
    [Authorize]
    public class PerfilController : ControllerBase
    {
        private readonly ComunidadConectaScaffoldContext _context;
        private readonly IWebHostEnvironment _environment;

        private const long TamanoMaximoFoto = 5 * 1024 * 1024;

        public PerfilController(
            ComunidadConectaScaffoldContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private int? ObtenerIdUsuarioActual()
        {
            var valor = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(valor, out int id)
                ? id
                : null;
        }

        // GET: api/perfil
        [HttpGet]
        public async Task<IActionResult> ObtenerPerfil()
        {
            var idUsuario = ObtenerIdUsuarioActual();

            if (idUsuario == null)
                return Unauthorized();

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.IdHabilidads)
                .FirstOrDefaultAsync(
                    u => u.IdUsuario == idUsuario);

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el perfil del usuario."
                });
            }

            var habilidadesDisponibles = await _context.Habilidades
                .AsNoTracking()
                .OrderBy(h => h.NombreHabilidad)
                .Select(h => new HabilidadPerfilDto
                {
                    IdHabilidad = h.IdHabilidad,
                    NombreHabilidad = h.NombreHabilidad
                })
                .ToListAsync();

            return Ok(new
            {
                perfil = MapearPerfil(usuario),
                habilidadesDisponibles
            });
        }

        // POST: api/perfil/foto
        [HttpPost("foto")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(5_500_000)]
        [RequestFormLimits(MultipartBodyLengthLimit = 5_500_000)]
        public async Task<IActionResult> SubirFotoPerfil(
            [FromForm] IFormFile archivo)
        {
            var idUsuario = ObtenerIdUsuarioActual();

            if (idUsuario == null)
                return Unauthorized();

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

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario.Value);

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el usuario."
                });
            }

            // Validar el contenido real del archivo.
            using var memoria = new MemoryStream();

            await archivo.CopyToAsync(memoria);

            byte[] firma = memoria.GetBuffer();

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

            string directorio = ObtenerDirectorioFotosPerfil();

            Directory.CreateDirectory(directorio);

            string nombreArchivo = $"{Guid.NewGuid():N}{extension}";

            string rutaFisica = Path.Combine(
                directorio,
                nombreArchivo);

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

            string? fotoAnterior = usuario.Foto;

            usuario.Foto = $"/uploads/perfiles/{nombreArchivo}";

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (System.IO.File.Exists(rutaFisica))
                    System.IO.File.Delete(rutaFisica);

                return Conflict(new
                {
                    mensaje = "No se pudo actualizar la fotografía del perfil."
                });
            }

            await EliminarFotoPerfilAnteriorAsync(
                fotoAnterior,
                usuario.IdUsuario);

            return Ok(new
            {
                mensaje = "Fotografía de perfil actualizada correctamente.",
                foto = usuario.Foto
            });
        }

        private string ObtenerDirectorioFotosPerfil()
        {
            string raizWeb = _environment.WebRootPath
                ?? Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot");

            return Path.Combine(
                raizWeb,
                "uploads",
                "perfiles");
        }

        private async Task EliminarFotoPerfilAnteriorAsync(
            string? ruta,
            int idUsuario)
        {
            const string prefijo = "/uploads/perfiles/";

            if (string.IsNullOrWhiteSpace(ruta) ||
                !ruta.StartsWith(
                    prefijo,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string nombreArchivo = ruta.Substring(prefijo.Length);

            if (string.IsNullOrWhiteSpace(nombreArchivo) ||
                Path.GetFileName(nombreArchivo) != nombreArchivo)
            {
                return;
            }

            bool sigueEnUso = await _context.Usuarios.AnyAsync(
                u => u.IdUsuario != idUsuario &&
                     u.Foto == ruta);

            if (sigueEnUso)
                return;

            string rutaFisica = Path.Combine(
                ObtenerDirectorioFotosPerfil(),
                nombreArchivo);

            try
            {
                if (System.IO.File.Exists(rutaFisica))
                    System.IO.File.Delete(rutaFisica);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine(
                    $"No se pudo eliminar la fotografía anterior: {ex.Message}");
            }
        }

        // PUT: api/perfil
        [HttpPut]
        public async Task<IActionResult> ActualizarPerfil(
            [FromBody] PerfilGuardarDto datos)
        {
            var idUsuario = ObtenerIdUsuarioActual();

            if (idUsuario == null)
                return Unauthorized();

            var error = ValidarPerfil(datos);

            if (error != null)
                return BadRequest(new { mensaje = error });

            var usuario = await _context.Usuarios
                .Include(u => u.IdHabilidads)
                .FirstOrDefaultAsync(
                    u => u.IdUsuario == idUsuario);

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el perfil del usuario."
                });
            }

            var correo = datos.Correo.Trim();

            bool correoExiste = await _context.Usuarios
                .AnyAsync(u =>
                    u.Correo == correo &&
                    u.IdUsuario != idUsuario);

            if (correoExiste)
            {
                return Conflict(new
                {
                    mensaje = "Ese correo ya está registrado por otro usuario."
                });
            }

            var idsHabilidades = datos.HabilidadesIds
                .Distinct()
                .ToList();

            var habilidades = await _context.Habilidades
                .Where(h => idsHabilidades.Contains(h.IdHabilidad))
                .ToListAsync();

            if (habilidades.Count != idsHabilidades.Count)
            {
                return BadRequest(new
                {
                    mensaje = "Una o varias habilidades seleccionadas no existen."
                });
            }

            var departamento = await CatalogosServicio.ResolverDepartamentoAsync(
                _context,
                datos.Departamento);

            if (!departamento.EsValido)
            {
                return BadRequest(new
                {
                    mensaje = "Selecciona un departamento del catálogo."
                });
            }

            usuario.Nombres = datos.Nombres.Trim();
            usuario.Apellidos = datos.Apellidos.Trim();
            usuario.Correo = correo;
            usuario.Telefono = NormalizarOpcional(datos.Telefono);
            usuario.Departamento = departamento.Nombre;
            usuario.Direccion = NormalizarOpcional(datos.Direccion);
            usuario.Biografia = NormalizarOpcional(datos.Biografia);

            // Actualizar la relación muchos a muchos.
            usuario.IdHabilidads.Clear();

            foreach (var habilidad in habilidades)
            {
                usuario.IdHabilidads.Add(habilidad);
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios del perfil. Verifica los datos."
                });
            }

            // Actualizar los datos de identidad de la cookie.
            await ActualizarDatosSesion(
                usuario.Nombres,
                usuario.Apellidos,
                usuario.Correo);

            return Ok(new
            {
                mensaje = "Perfil actualizado correctamente.",
                perfil = MapearPerfil(usuario)
            });
        }

        // PUT: api/perfil/contrasena
        [HttpPut("contrasena")]
        public async Task<IActionResult> ActualizarContrasena(
            [FromBody] CambiarContrasenaDto datos)
        {
            var idUsuario = ObtenerIdUsuarioActual();

            if (idUsuario == null)
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(datos.ContrasenaActual) ||
                string.IsNullOrWhiteSpace(datos.NuevaContrasena) ||
                string.IsNullOrWhiteSpace(datos.ConfirmarContrasena))
            {
                return BadRequest(new
                {
                    mensaje = "Completa todos los campos de contraseña."
                });
            }

            if (datos.NuevaContrasena.Length < 8)
            {
                return BadRequest(new
                {
                    mensaje = "La nueva contraseña debe tener al menos 8 caracteres."
                });
            }

            if (Encoding.UTF8.GetByteCount(datos.NuevaContrasena) > 72)
            {
                return BadRequest(new
                {
                    mensaje = "La nueva contraseña supera el límite de 72 bytes admitido por BCrypt."
                });
            }

            if (datos.NuevaContrasena != datos.ConfirmarContrasena)
            {
                return BadRequest(new
                {
                    mensaje = "La nueva contraseña y su confirmación no coinciden."
                });
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(
                    u => u.IdUsuario == idUsuario);

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontró el usuario."
                });
            }

            if (!SeguridadSesion.VerificarContrasena(
                    datos.ContrasenaActual,
                    usuario.Contrasena))
            {
                return BadRequest(new
                {
                    mensaje = "La contraseña actual es incorrecta."
                });
            }

            if (SeguridadSesion.VerificarContrasena(
                    datos.NuevaContrasena,
                    usuario.Contrasena))
            {
                return BadRequest(new
                {
                    mensaje = "La nueva contraseña debe ser diferente de la actual."
                });
            }

            usuario.Contrasena = BCrypt.Net.BCrypt.HashPassword(
                datos.NuevaContrasena);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudo actualizar la contraseña."
                });
            }

            // Las demás sesiones abiertas quedan invalidadas por el nuevo sello.
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                SeguridadSesion.CrearPrincipal(
                    usuario.IdUsuario,
                    usuario.Nombres,
                    usuario.Apellidos,
                    usuario.Correo,
                    usuario.Rol,
                    usuario.Contrasena));

            return Ok(new
            {
                mensaje = "Contraseña actualizada correctamente. Las demás sesiones abiertas se cerraron."
            });
        }

        // Validar información personal
        private static string? ValidarPerfil(
            PerfilGuardarDto datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Nombres))
                return "Los nombres son obligatorios.";

            if (string.IsNullOrWhiteSpace(datos.Apellidos))
                return "Los apellidos son obligatorios.";

            if (string.IsNullOrWhiteSpace(datos.Correo))
                return "El correo electrónico es obligatorio.";

            if (datos.Nombres.Trim().Length > 50)
                return "Los nombres no pueden superar los 50 caracteres.";

            if (datos.Apellidos.Trim().Length > 50)
                return "Los apellidos no pueden superar los 50 caracteres.";

            if (datos.Correo.Trim().Length > 100)
                return "El correo no puede superar los 100 caracteres.";

            if (!System.Net.Mail.MailAddress.TryCreate(
                    datos.Correo.Trim(), out var direccionCorreo) ||
                direccionCorreo.Address != datos.Correo.Trim())
            {
                return "Introduce un correo electrónico válido.";
            }

            if (!string.IsNullOrWhiteSpace(datos.Telefono))
            {
                var telefono = datos.Telefono.Trim();

                if (telefono.Length < 8 ||
                    telefono.Length > 15 ||
                    !telefono.Any(char.IsDigit) ||
                    !telefono.All(c => char.IsDigit(c) || "+() -".Contains(c)))
                {
                    return "Introduce un teléfono válido de entre 8 y 15 caracteres.";
                }
            }

            if (datos.Departamento?.Length > 100)
                return "El departamento no puede superar los 100 caracteres.";

            if (datos.Direccion?.Length > 150)
                return "La dirección no puede superar los 150 caracteres.";

            if (datos.Biografia?.Length > 1000)
                return "La biografía no puede superar los 1000 caracteres.";

            if (datos.Foto?.Length > 255)
                return "La dirección de la fotografía no puede superar los 255 caracteres.";

            return null;
        }

        private static string? NormalizarOpcional(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? null
                : valor.Trim();
        }

        // Actualizar nombre y correo en la cookie actual.
        private async Task ActualizarDatosSesion(
            string nombres,
            string apellidos,
            string correo)
        {
            var claims = User.Claims
                .Where(c =>
                    c.Type != ClaimTypes.Name &&
                    c.Type != ClaimTypes.Email)
                .ToList();

            claims.Add(new Claim(
                ClaimTypes.Name,
                $"{nombres} {apellidos}"));

            claims.Add(new Claim(
                ClaimTypes.Email,
                correo));

            var identidad = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme,
                ClaimTypes.Name,
                ClaimTypes.Role);

            var principal = new ClaimsPrincipal(identidad);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal);
        }

        private static PerfilRespuestaDto MapearPerfil(
            Usuario usuario)
        {
            return new PerfilRespuestaDto
            {
                IdUsuario = usuario.IdUsuario,
                Nombres = usuario.Nombres,
                Apellidos = usuario.Apellidos,
                Correo = usuario.Correo,
                Telefono = usuario.Telefono,
                Departamento = usuario.Departamento,
                Direccion = usuario.Direccion,
                Biografia = usuario.Biografia,
                Foto = usuario.Foto,
                Rol = usuario.Rol,
                FechaRegistro = usuario.FechaRegistro,

                Habilidades = usuario.IdHabilidads
                    .OrderBy(h => h.NombreHabilidad)
                    .Select(h => new HabilidadPerfilDto
                    {
                        IdHabilidad = h.IdHabilidad,
                        NombreHabilidad = h.NombreHabilidad
                    })
                    .ToList()
            };
        }
    }

    public class PerfilGuardarDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        public string Nombres { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(50)]
        public string Apellidos { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(100)]
        [System.ComponentModel.DataAnnotations.EmailAddress]
        public string Correo { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.StringLength(15)]
        public string? Telefono { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(100)]
        public string? Departamento { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(150)]
        public string? Direccion { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(1000)]
        public string? Biografia { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(255)]
        public string? Foto { get; set; }

        public List<int> HabilidadesIds { get; set; } = new();
    }

    public class CambiarContrasenaDto
    {
        public string ContrasenaActual { get; set; } = string.Empty;

        public string NuevaContrasena { get; set; } = string.Empty;

        public string ConfirmarContrasena { get; set; } = string.Empty;
    }

    public class PerfilRespuestaDto
    {
        public int IdUsuario { get; set; }

        public string Nombres { get; set; } = string.Empty;

        public string Apellidos { get; set; } = string.Empty;

        public string Correo { get; set; } = string.Empty;

        public string? Telefono { get; set; }

        public string? Departamento { get; set; }

        public string? Direccion { get; set; }

        public string? Biografia { get; set; }

        public string? Foto { get; set; }

        public string? Rol { get; set; }

        public DateTime? FechaRegistro { get; set; }

        public List<HabilidadPerfilDto> Habilidades { get; set; } = new();
    }

    public class HabilidadPerfilDto
    {
        public int IdHabilidad { get; set; }

        public string NombreHabilidad { get; set; } = string.Empty;
    }
}