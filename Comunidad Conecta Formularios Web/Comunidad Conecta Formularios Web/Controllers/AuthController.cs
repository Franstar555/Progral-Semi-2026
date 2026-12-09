using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ComunidadConectaContext _context;

        public AuthController(ComunidadConectaContext context)
        {
            _context = context;
        }

        // POST: api/auth/login
        [HttpPost("login")]
        public async Task<IActionResult> IniciarSesion([FromBody] LoginRequest datos)
        {
            if (string.IsNullOrWhiteSpace(datos.correo) ||
                string.IsNullOrWhiteSpace(datos.contrasena))
            {
                return BadRequest(new
                {
                    mensaje = "Ingresa el correo y la contraseña."
                });
            }

            var correo = datos.correo.Trim();

            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.correo == correo);

            if (usuario == null ||
                !SeguridadSesion.VerificarContrasena(datos.contrasena, usuario.contrasena))
            {
                return Unauthorized(new
                {
                    mensaje = "Correo o contraseña incorrectos."
                });
            }

            var principal = SeguridadSesion.CrearPrincipal(
                usuario.id_usuario,
                usuario.nombres,
                usuario.apellidos,
                usuario.correo,
                usuario.rol,
                usuario.contrasena);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal);

            return Ok(new
            {
                mensaje = "Inicio de sesión correcto.",
                usuario = new
                {
                    usuario.id_usuario,
                    usuario.nombres,
                    usuario.apellidos,
                    usuario.correo,
                    rol = SeguridadSesion.NormalizarRol(usuario.rol)
                }
            });
        }

        // POST: api/auth/logout
        [HttpPost("logout")]
        public async Task<IActionResult> CerrarSesion()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return Ok(new
            {
                mensaje = "Sesión cerrada correctamente."
            });
        }

        public class LoginRequest
        {
            public string correo { get; set; } = string.Empty;
            public string contrasena { get; set; } = string.Empty;
        }
    }
}
