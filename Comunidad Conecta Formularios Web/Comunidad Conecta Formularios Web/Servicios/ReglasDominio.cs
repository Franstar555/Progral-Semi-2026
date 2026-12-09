using System.Globalization;
using System.Text;

namespace Comunidad_Conecta_Formularios_Web.Servicios;

public static class TextoNormalizado
{
    public static string Normalizar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return string.Empty;

        var descompuesto = valor.Trim().Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        var espacioPendiente = false;

        foreach (var caracter in descompuesto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(caracter);

            if (categoria == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsWhiteSpace(caracter))
            {
                espacioPendiente = resultado.Length > 0;
                continue;
            }

            if (espacioPendiente)
            {
                resultado.Append(' ');
                espacioPendiente = false;
            }

            resultado.Append(char.ToLowerInvariant(caracter));
        }

        return resultado.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string? Limpiar(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }
}

public static class EstadosDominio
{
    public static class Solicitud
    {
        public const string Pendiente = "Pendiente";
        public const string Activa = "Activa";
        public const string EnProceso = "En proceso";
        public const string Resuelta = "Resuelta";
        public const string Cancelada = "Cancelada";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Pendiente, Activa, EnProceso, Resuelta, Cancelada };
    }

    public static class Oferta
    {
        public const string Disponible = "Disponible";
        public const string EnProceso = "En proceso";
        public const string Finalizada = "Finalizada";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Disponible, EnProceso, Finalizada };
    }

    public static class Ayuda
    {
        public const string EnProceso = "En proceso";
        public const string Finalizada = "Finalizada";
        public const string Cancelada = "Cancelada";

        public static readonly IReadOnlyList<string> Todos =
            new[] { EnProceso, Finalizada, Cancelada };
    }

    public static class Donacion
    {
        public const string Disponible = "Disponible";
        public const string EnProceso = "En proceso";
        public const string Entregada = "Entregada";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Disponible, EnProceso, Entregada };
    }

    public static class Reporte
    {
        public const string Pendiente = "Pendiente";
        public const string EnSeguimiento = "En seguimiento";
        public const string Resuelto = "Resuelto";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Pendiente, EnSeguimiento, Resuelto };
    }

    public static class Mascota
    {
        public const string Perdida = "Perdida";
        public const string Encontrada = "Encontrada";
        public const string EnAdopcion = "En adopción";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Perdida, Encontrada, EnAdopcion };
    }

    public static class Actividad
    {
        public const string Programada = "Programada";
        public const string EnCurso = "En curso";
        public const string Finalizada = "Finalizada";
        public const string Cancelada = "Cancelada";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Programada, EnCurso, Finalizada, Cancelada };
    }

    public static class Participacion
    {
        public const string Inscrito = "Inscrito";
        public const string Asistio = "Asistió";
        public const string Cancelado = "Cancelado";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Inscrito, Asistio, Cancelado };
    }

    public static class Prioridad
    {
        public const string Alta = "Alta";
        public const string Media = "Media";
        public const string Baja = "Baja";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Alta, Media, Baja };
    }

    public static class Rol
    {
        public const string Administrador = "Administrador";
        public const string Ciudadano = "Ciudadano";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Administrador, Ciudadano };
    }

    public static string? Canonico(string? valor, IEnumerable<string> permitidos)
    {
        var buscado = TextoNormalizado.Normalizar(valor);

        if (buscado.Length == 0)
            return null;

        foreach (var permitido in permitidos)
        {
            if (TextoNormalizado.Normalizar(permitido) == buscado)
                return permitido;
        }

        return null;
    }

    public static string Mostrar(string? valor, IEnumerable<string> permitidos, string predeterminado)
    {
        return Canonico(valor, permitidos) ?? (string.IsNullOrWhiteSpace(valor) ? predeterminado : valor.Trim());
    }

    public static bool Es(string? actual, string esperado)
    {
        return TextoNormalizado.Normalizar(actual) == TextoNormalizado.Normalizar(esperado);
    }
}
