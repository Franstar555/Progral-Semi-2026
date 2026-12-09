using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Comunidad_Conecta_Formularios_Web.Servicios;

public static class RespuestasValidacion
{
    private static readonly Dictionary<string, string> NombresCampos =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["idCategoria"] = "categoría",
            ["idDepartamento"] = "departamento",
            ["idUbicacion"] = "ubicación",
            ["idUsuario"] = "usuario",
            ["idUsuarioReceptor"] = "beneficiario",
            ["idSolicitud"] = "solicitud",
            ["idOferta"] = "oferta",
            ["idHabilidad"] = "habilidad",
            ["titulo"] = "título",
            ["descripcion"] = "descripción",
            ["direccion"] = "dirección",
            ["fechaPublicacion"] = "fecha de publicación",
            ["fechaReporte"] = "fecha del reporte",
            ["habilidadesIds"] = "habilidades",
            ["nombreHabilidad"] = "nombre de la habilidad",
            ["contrasena"] = "contraseña",
            ["telefono"] = "teléfono",
            ["biografia"] = "biografía"
        };

    public static IActionResult CrearRespuesta(ActionContext contexto)
    {
        var errores = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        foreach (var par in contexto.ModelState)
        {
            var entrada = par.Value;

            if (entrada == null || entrada.Errors.Count == 0)
                continue;

            var campo = NombreCampo(par.Key);

            errores[campo] = entrada.Errors
                .Select(error => Traducir(campo, error))
                .Distinct()
                .ToArray();
        }

        var mensaje = errores.Values
            .SelectMany(lista => lista)
            .FirstOrDefault() ?? "Los datos enviados no son válidos.";

        return new BadRequestObjectResult(new
        {
            mensaje,
            errores
        });
    }

    private static string NombreCampo(string clave)
    {
        var limpio = clave.Replace("$", string.Empty).Trim('.');
        var punto = limpio.LastIndexOf('.');

        if (punto >= 0)
            limpio = limpio[(punto + 1)..];

        var corchete = limpio.IndexOf('[');

        if (corchete >= 0)
            limpio = limpio[..corchete];

        if (string.IsNullOrWhiteSpace(limpio))
            return "datos";

        return NombresCampos.TryGetValue(limpio, out var nombre)
            ? nombre
            : char.ToLowerInvariant(limpio[0]) + limpio[1..];
    }

    private static string Traducir(string campo, ModelError error)
    {
        var mensaje = error.ErrorMessage ?? string.Empty;

        if (error.Exception != null ||
            mensaje.Length == 0 ||
            mensaje.Contains("could not be converted", StringComparison.OrdinalIgnoreCase) ||
            mensaje.StartsWith("The JSON", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("is invalid", StringComparison.OrdinalIgnoreCase))
        {
            return $"El campo «{campo}» tiene un formato no válido.";
        }

        if (mensaje.StartsWith("A non-empty request body is required", StringComparison.OrdinalIgnoreCase))
            return "No se recibieron datos en la solicitud.";

        if (mensaje.EndsWith("field is required.", StringComparison.OrdinalIgnoreCase))
            return $"El campo «{campo}» es obligatorio.";

        if (mensaje.Contains("maximum length", StringComparison.OrdinalIgnoreCase) ||
            mensaje.Contains("minimum length", StringComparison.OrdinalIgnoreCase))
        {
            return $"El campo «{campo}» no cumple la longitud permitida.";
        }

        if (mensaje.Contains("must be between", StringComparison.OrdinalIgnoreCase))
            return $"El campo «{campo}» tiene un valor fuera del rango permitido.";

        if (mensaje.Contains("e-mail address", StringComparison.OrdinalIgnoreCase))
            return "Introduce un correo electrónico válido.";

        return mensaje;
    }
}
