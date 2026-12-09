using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Comunidad_Conecta_Formularios_Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Servicios;

public static class SeguridadSesion
{
    public const string TipoClaimSello = "comunidadconecta:sello";

    public static int? ObtenerIdUsuario(this ClaimsPrincipal usuario)
    {
        var valor = usuario.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : null;
    }

    public static string NormalizarRol(string? rol)
    {
        return EstadosDominio.Canonico(rol, EstadosDominio.Rol.Todos) ?? EstadosDominio.Rol.Ciudadano;
    }

    public static string CalcularSello(string? hashContrasena)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(hashContrasena ?? string.Empty));
        return Convert.ToHexString(bytes, 0, 16);
    }

    public static bool VerificarContrasena(string contrasena, string? hashAlmacenado)
    {
        if (string.IsNullOrEmpty(hashAlmacenado))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(contrasena, hashAlmacenado);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static ClaimsPrincipal CrearPrincipal(
        int idUsuario,
        string nombres,
        string apellidos,
        string correo,
        string? rol,
        string? hashContrasena)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, idUsuario.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, $"{nombres} {apellidos}".Trim()),
            new(ClaimTypes.Email, correo),
            new(ClaimTypes.Role, NormalizarRol(rol)),
            new(TipoClaimSello, CalcularSello(hashContrasena))
        };

        var identidad = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimTypes.Name,
            ClaimTypes.Role);

        return new ClaimsPrincipal(identidad);
    }

    public static string InicioPorRol(ClaimsPrincipal usuario)
    {
        return usuario.IsInRole(EstadosDominio.Rol.Administrador)
            ? "/paginas/inicio.html"
            : "/paginas/inicio-ciudadano.html";
    }

    public static async Task ValidarPrincipalAsync(CookieValidatePrincipalContext contexto)
    {
        if (!RequiereValidacion(contexto.HttpContext.Request.Path))
            return;

        var principal = contexto.Principal;
        var idUsuario = principal?.ObtenerIdUsuario();
        var rolCookie = principal?.FindFirstValue(ClaimTypes.Role);
        var selloCookie = principal?.FindFirstValue(TipoClaimSello);

        if (idUsuario == null || string.IsNullOrEmpty(selloCookie) || string.IsNullOrEmpty(rolCookie))
        {
            await RechazarAsync(contexto);
            return;
        }

        var baseDatos = contexto.HttpContext.RequestServices
            .GetRequiredService<ComunidadConectaContext>();

        var datos = await baseDatos.Usuarios
            .AsNoTracking()
            .Where(u => u.id_usuario == idUsuario.Value)
            .Select(u => new { u.rol, u.contrasena })
            .FirstOrDefaultAsync(contexto.HttpContext.RequestAborted);

        var sesionVigente =
            datos != null &&
            string.Equals(NormalizarRol(datos.rol), rolCookie, StringComparison.Ordinal) &&
            string.Equals(CalcularSello(datos.contrasena), selloCookie, StringComparison.Ordinal);

        if (!sesionVigente)
            await RechazarAsync(contexto);
    }

    private static bool RequiereValidacion(PathString ruta)
    {
        return !ruta.HasValue
            || ruta.Value == "/"
            || ruta.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || ruta.StartsWithSegments("/paginas", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task RechazarAsync(CookieValidatePrincipalContext contexto)
    {
        contexto.RejectPrincipal();
        await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}

public static class SeguridadHttp
{
    public static bool OrigenPermitido(HttpRequest solicitud)
    {
        var origen = solicitud.Headers.Origin.ToString();

        if (string.IsNullOrEmpty(origen))
        {
            var referencia = solicitud.Headers.Referer.ToString();

            if (string.IsNullOrEmpty(referencia))
                return true;

            origen = referencia;
        }

        if (!Uri.TryCreate(origen, UriKind.Absolute, out var uri))
            return false;

        return string.Equals(
            uri.Authority,
            solicitud.Host.Value,
            StringComparison.OrdinalIgnoreCase);
    }

    public static bool EsMetodoSeguro(string metodo)
    {
        return HttpMethods.IsGet(metodo)
            || HttpMethods.IsHead(metodo)
            || HttpMethods.IsOptions(metodo)
            || HttpMethods.IsTrace(metodo);
    }
}
