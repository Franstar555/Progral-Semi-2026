using System.Security.Claims;
using System.Text;
using System.Net.Mail;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [Authorize(Roles = "Administrador")]
    [ApiController]
    [Route("api/usuarios")]
    public class UsuariosController : ControllerBase
    {
        private readonly ComunidadConectaContext _context;
        private readonly ComunidadConectaScaffoldContext _scaffoldContext;

        private static readonly HashSet<string> RolesPermitidos =
            new(StringComparer.Ordinal)
            {
                "Administrador",
                "Ciudadano"
            };

        public UsuariosController(
            ComunidadConectaContext context,
            ComunidadConectaScaffoldContext scaffoldContext)
        {
            _context = context;
            _scaffoldContext = scaffoldContext;
        }

        // Identificar al usuario autenticado.
        private int? ObtenerIdUsuarioActual()
        {
            var valor = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(valor, out int id)
                ? id
                : null;
        }

        // GET: api/usuarios
        [HttpGet]
        public async Task<IActionResult> ObtenerUsuarios()
        {
            var usuarios = await _context.Usuarios
                .AsNoTracking()
                .Select(u => new
                {
                    u.id_usuario,
                    u.nombres,
                    u.apellidos,
                    u.correo,
                    u.telefono,
                    u.departamento,
                    u.direccion,
                    u.biografia,
                    u.foto,
                    u.rol,
                    u.fecha_registro
                })
                .OrderBy(u => u.nombres)
                .ThenBy(u => u.apellidos)
                .ToListAsync();

            return Ok(usuarios);
        }

        // GET: api/usuarios/donantes
        [HttpGet("donantes")]
        public async Task<IActionResult> ObtenerDonantes()
        {
            var donantes = await _context.Usuarios
                .AsNoTracking()
                .Where(u =>
                    u.rol == "Ciudadano" ||
                    u.rol == "Administrador")
                .OrderBy(u => u.nombres)
                .ThenBy(u => u.apellidos)
                .Select(u => new
                {
                    id_usuario = u.id_usuario,
                    nombreCompleto = u.nombres + " " + u.apellidos,
                    correo = u.correo
                })
                .ToListAsync();

            return Ok(donantes);
        }

        // GET: api/usuarios/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerUsuario(int id)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Where(u => u.id_usuario == id)
                .Select(u => new
                {
                    u.id_usuario,
                    u.nombres,
                    u.apellidos,
                    u.correo,
                    u.telefono,
                    u.departamento,
                    u.direccion,
                    u.biografia,
                    u.foto,
                    u.rol,
                    u.fecha_registro
                })
                .FirstOrDefaultAsync();

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            return Ok(usuario);
        }

        // PUT: api/usuarios/1
        [HttpPut("{id:int}")]
        public async Task<IActionResult> EditarUsuario(
            int id,
            [FromBody] EditarUsuarioRequest datos)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del usuario no es válido."
                });
            }

            var error = ValidarDatosPersonales(
                datos.nombres,
                datos.apellidos,
                datos.correo,
                datos.telefono,
                datos.departamento,
                datos.direccion,
                datos.biografia,
                datos.foto);

            if (error != null)
                return BadRequest(new { mensaje = error });

            if (string.IsNullOrWhiteSpace(datos.rol) ||
                !RolesPermitidos.Contains(datos.rol.Trim()))
            {
                return BadRequest(new
                {
                    mensaje = "El rol seleccionado no es válido."
                });
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.id_usuario == id);

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            var idActual = ObtenerIdUsuarioActual();

            // Un administrador no puede cambiar su propio rol.
            if (idActual == id &&
                SeguridadSesion.NormalizarRol(datos.rol) != SeguridadSesion.NormalizarRol(usuario.rol))
            {
                return Conflict(new
                {
                    mensaje = "No puedes modificar tu propio rol."
                });
            }

            var correo = datos.correo.Trim();

            bool correoExiste = await _context.Usuarios
                .AnyAsync(u =>
                    u.correo == correo &&
                    u.id_usuario != id);

            if (correoExiste)
            {
                return Conflict(new
                {
                    mensaje = "Ese correo ya está registrado."
                });
            }

            var departamento = await CatalogosServicio.ResolverDepartamentoAsync(
                _scaffoldContext,
                datos.departamento);

            if (!departamento.EsValido)
            {
                return BadRequest(new
                {
                    mensaje = "Selecciona un departamento del catálogo."
                });
            }

            var fotoSolicitada = NormalizarOpcional(datos.foto);

            if (fotoSolicitada != null &&
                !string.Equals(fotoSolicitada, usuario.foto, StringComparison.Ordinal))
            {
                return BadRequest(new
                {
                    mensaje = "La fotografía solo puede cambiarla la persona usuaria desde su perfil. Para quitarla, deja el campo vacío."
                });
            }

            usuario.nombres = datos.nombres.Trim();
            usuario.apellidos = datos.apellidos.Trim();
            usuario.correo = correo;

            usuario.telefono = NormalizarOpcional(datos.telefono);
            usuario.departamento = departamento.Nombre;
            usuario.direccion = NormalizarOpcional(datos.direccion);
            usuario.biografia = NormalizarOpcional(datos.biografia);
            usuario.foto = fotoSolicitada;

            usuario.rol = SeguridadSesion.NormalizarRol(datos.rol);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se pudieron guardar los cambios. Verifica los datos."
                });
            }

            // Si se modificó la propia cuenta, actualizar la cookie.
            if (idActual == id)
            {
                await ActualizarSesion(usuario);
            }

            return Ok(new
            {
                mensaje = "Usuario actualizado correctamente.",
                usuario.id_usuario,
                usuario.nombres,
                usuario.apellidos,
                usuario.correo,
                usuario.rol
            });
        }

        // DELETE: api/usuarios/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> EliminarUsuario(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del usuario no es válido."
                });
            }

            var idActual = ObtenerIdUsuarioActual();

            if (idActual == id)
            {
                return Conflict(new
                {
                    mensaje = "No puedes eliminar tu propia cuenta."
                });
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.id_usuario == id);

            if (usuario == null)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            var referencias = await ObtenerReferenciasUsuario(id);

            if (referencias.Count > 0)
            {
                return Conflict(new
                {
                    mensaje =
                        "No se puede eliminar este usuario porque tiene registros relacionados en: " +
                        string.Join(", ", referencias) + "."
                });
            }

            _context.Usuarios.Remove(usuario);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    mensaje = "No se puede eliminar el usuario porque existen registros relacionados en la base de datos."
                });
            }

            return Ok(new
            {
                mensaje = "Usuario eliminado correctamente."
            });
        }

        // Comprobar las relaciones reales antes de eliminar.
        private async Task<List<string>> ObtenerReferenciasUsuario(int id)
        {
            var referencias = new List<string>();

            if (await _scaffoldContext.Actividades
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Actividades");
            }

            if (await _scaffoldContext.Donaciones
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Donaciones");
            }

            if (await _scaffoldContext.Donaciones
                .AnyAsync(x => x.IdUsuarioReceptor == id))
            {
                referencias.Add("Donaciones recibidas");
            }

            if (await _scaffoldContext.Mascotas
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Mascotas");
            }

            if (await _scaffoldContext.Mensajes
                .AnyAsync(x =>
                    x.IdEmisor == id ||
                    x.IdReceptor == id))
            {
                referencias.Add("Mensajes");
            }

            if (await _scaffoldContext.OfertasAyuda
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Ofertas de ayuda");
            }

            if (await _scaffoldContext.ParticipantesActividads
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Participantes de actividades");
            }

            if (await _scaffoldContext.ReportesComunitarios
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Reportes comunitarios");
            }

            if (await _scaffoldContext.SolicitudesAyuda
                .AnyAsync(x => x.IdUsuario == id))
            {
                referencias.Add("Solicitudes de ayuda");
            }

            var tieneHabilidades = await _scaffoldContext.Usuarios
                .Where(x => x.IdUsuario == id)
                .Select(x => x.IdHabilidads.Any())
                .FirstOrDefaultAsync();

            if (tieneHabilidades)
            {
                referencias.Add("Habilidades del usuario");
            }

            return referencias;
        }

        // POST: api/usuarios
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> CrearUsuario(
            [FromBody] CrearUsuarioRequest datos)
        {
            if (datos == null)
            {
                return BadRequest(new
                {
                    mensaje = "No se recibieron datos para el registro."
                });
            }

            // Normalizar datos
            var nombres = datos.nombres?.Trim() ?? "";
            var apellidos = datos.apellidos?.Trim() ?? "";
            var correo = datos.correo?.Trim() ?? "";
            var telefono = datos.telefono?.Trim() ?? "";
            var contrasena = datos.contrasena ?? "";

            var departamento = string.IsNullOrWhiteSpace(datos.departamento)
                ? null
                : datos.departamento.Trim();

            var direccion = string.IsNullOrWhiteSpace(datos.direccion)
                ? null
                : datos.direccion.Trim();

            var biografia = string.IsNullOrWhiteSpace(datos.biografia)
                ? null
                : datos.biografia.Trim();

            // Validar campos obligatorios
            if (string.IsNullOrWhiteSpace(nombres) ||
                string.IsNullOrWhiteSpace(apellidos) ||
                string.IsNullOrWhiteSpace(correo) ||
                string.IsNullOrWhiteSpace(telefono) ||
                string.IsNullOrWhiteSpace(contrasena))
            {
                return BadRequest(new
                {
                    mensaje = "Completa todos los campos obligatorios."
                });
            }

            // Validar longitud de nombres
            if (nombres.Length > 50)
            {
                return BadRequest(new
                {
                    mensaje = "Los nombres no pueden superar los 50 caracteres."
                });
            }

            if (apellidos.Length > 50)
            {
                return BadRequest(new
                {
                    mensaje = "Los apellidos no pueden superar los 50 caracteres."
                });
            }

            // Validar correo
            if (correo.Length > 100)
            {
                return BadRequest(new
                {
                    mensaje = "El correo no puede superar los 100 caracteres."
                });
            }

            if (!System.Net.Mail.MailAddress.TryCreate(
                    correo, out var direccionCorreo) ||
                direccionCorreo == null ||
                direccionCorreo.Address != correo)
            {
                return BadRequest(new
                {
                    mensaje = "Introduce un correo electrónico válido."
                });
            }

            // Validar teléfono
            if (telefono.Length < 8 ||
                telefono.Length > 15 ||
                !telefono.Any(char.IsDigit) ||
                !telefono.All(c =>
                    char.IsDigit(c) || "+() -".Contains(c)))
            {
                return BadRequest(new
                {
                    mensaje = "Introduce un teléfono válido de entre 8 y 15 caracteres."
                });
            }

            // Validar contraseña
            if (contrasena.Length < 8)
            {
                return BadRequest(new
                {
                    mensaje = "La contraseña debe tener al menos 8 caracteres."
                });
            }

            if (System.Text.Encoding.UTF8.GetByteCount(contrasena) > 72)
            {
                return BadRequest(new
                {
                    mensaje = "La contraseña supera el límite de 72 bytes admitido."
                });
            }

            // Validar campos opcionales
            var departamentoCatalogo = await CatalogosServicio.ResolverDepartamentoAsync(
                _scaffoldContext,
                departamento);

            if (!departamentoCatalogo.EsValido)
            {
                return BadRequest(new
                {
                    mensaje = "Selecciona un departamento del catálogo."
                });
            }

            if (direccion?.Length > 150)
            {
                return BadRequest(new
                {
                    mensaje = "La dirección no puede superar los 150 caracteres."
                });
            }

            if (biografia?.Length > 1000)
            {
                return BadRequest(new
                {
                    mensaje = "La biografía no puede superar los 1000 caracteres."
                });
            }

            // Comprobar si el correo ya existe
            bool correoExiste = await _context.Usuarios
                .AnyAsync(u => u.correo == correo);

            if (correoExiste)
            {
                return Conflict(new
                {
                    mensaje = "Ese correo ya está registrado."
                });
            }

            // Crear usuario
            var usuario = new Usuario
            {
                nombres = nombres,
                apellidos = apellidos,
                correo = correo,

                // Nunca almacenar contraseñas en texto plano.
                contrasena = BCrypt.Net.BCrypt.HashPassword(contrasena),

                telefono = telefono,
                departamento = departamentoCatalogo.Nombre,
                direccion = direccion,
                biografia = biografia,

                // La fotografía se carga después desde el perfil.
                foto = null,

                // El usuario no puede elegir su propio rol.
                rol = "Ciudadano",

                fecha_registro = DateTime.Now
            };

            _context.Usuarios.Add(usuario);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is Microsoft.Data.SqlClient.SqlException sqlException &&
                (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                return Conflict(new
                {
                    mensaje = "Ese correo ya está registrado."
                });
            }
            catch (DbUpdateException)
            {
                return StatusCode(500, new
                {
                    mensaje = "No se pudo completar el registro. Inténtalo nuevamente."
                });
            }

            return CreatedAtAction(
                nameof(ObtenerUsuario),
                new { id = usuario.id_usuario },
                new
                {
                    mensaje = "Usuario registrado correctamente.",
                    usuario.id_usuario,
                    usuario.nombres,
                    usuario.apellidos,
                    usuario.correo,
                    usuario.rol
                });
        }
        // ============================================
        // VALIDAR DATOS PERSONALES
        // ============================================

        private static string? ValidarDatosPersonales(
            string? nombres,
            string? apellidos,
            string? correo,
            string? telefono,
            string? departamento,
            string? direccion,
            string? biografia,
            string? foto)
        {
            if (string.IsNullOrWhiteSpace(nombres))
                return "Los nombres son obligatorios.";

            if (string.IsNullOrWhiteSpace(apellidos))
                return "Los apellidos son obligatorios.";

            if (string.IsNullOrWhiteSpace(correo))
                return "El correo electrónico es obligatorio.";

            if (nombres.Trim().Length > 50)
                return "Los nombres no pueden superar los 50 caracteres.";

            if (apellidos.Trim().Length > 50)
                return "Los apellidos no pueden superar los 50 caracteres.";

            correo = correo.Trim();

            if (correo.Length > 100)
                return "El correo no puede superar los 100 caracteres.";

            if (!MailAddress.TryCreate(correo, out var correoValidado) ||
                correoValidado == null ||
                correoValidado.Address != correo)
            {
                return "Introduce un correo electrónico válido.";
            }

            if (!string.IsNullOrWhiteSpace(telefono))
            {
                var telefonoLimpio = telefono.Trim();

                if (telefonoLimpio.Length < 8 ||
                    telefonoLimpio.Length > 15 ||
                    !telefonoLimpio.Any(char.IsDigit) ||
                    !telefonoLimpio.All(c => char.IsDigit(c) || "+() -".Contains(c)))
                {
                    return "Introduce un teléfono válido de entre 8 y 15 caracteres.";
                }
            }

            if (departamento?.Trim().Length > 100)
                return "El departamento no puede superar los 100 caracteres.";

            if (direccion?.Trim().Length > 150)
                return "La dirección no puede superar los 150 caracteres.";

            if (biografia?.Trim().Length > 1000)
                return "La biografía no puede superar los 1000 caracteres.";

            if (foto?.Trim().Length > 255)
                return "La fotografía no puede superar los 255 caracteres.";

            return null;
        }


        // ============================================
        // NORMALIZAR CAMPOS OPCIONALES
        // ============================================

        private static string? NormalizarOpcional(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? null
                : valor.Trim();
        }


        // ============================================
        // ACTUALIZAR SESIÓN DEL USUARIO
        // ============================================

        private async Task ActualizarSesion(Usuario usuario)
        {
            var claims = User.Claims
                .Where(c =>
                    c.Type != ClaimTypes.Name &&
                    c.Type != ClaimTypes.Email)
                .ToList();

            claims.Add(new Claim(
                ClaimTypes.Name,
                $"{usuario.nombres} {usuario.apellidos}"));

            claims.Add(new Claim(
                ClaimTypes.Email,
                usuario.correo));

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
        // DTO para editar usuarios.
        public class EditarUsuarioRequest
        {
            public string nombres { get; set; } = string.Empty;
            public string apellidos { get; set; } = string.Empty;
            public string correo { get; set; } = string.Empty;
            public string? telefono { get; set; }
            public string? departamento { get; set; }
            public string? direccion { get; set; }
            public string? biografia { get; set; }
            public string? foto { get; set; }
            public string rol { get; set; } = string.Empty;
        }

        // DTO para crear usuarios.
        public class CrearUsuarioRequest
        {
            public string nombres { get; set; } = string.Empty;
            public string apellidos { get; set; } = string.Empty;
            public string correo { get; set; } = string.Empty;
            public string contrasena { get; set; } = string.Empty;
            public string? telefono { get; set; }
            public string? departamento { get; set; }
            public string? direccion { get; set; }
            public string? biografia { get; set; }
            public string? foto { get; set; }
        }
    }
}