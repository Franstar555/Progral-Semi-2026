using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Servicios;

public sealed record ResultadoDepartamento(bool EsValido, string? Nombre);

public static class CatalogosServicio
{
    public static async Task<ResultadoDepartamento> ResolverDepartamentoAsync(
        ComunidadConectaScaffoldContext contexto,
        string? valor,
        CancellationToken cancelacion = default)
    {
        var buscado = TextoNormalizado.Normalizar(valor);

        if (buscado.Length == 0)
            return new ResultadoDepartamento(true, null);

        var nombres = await contexto.Departamentos
            .AsNoTracking()
            .Select(d => d.Nombre)
            .ToListAsync(cancelacion);

        var oficial = nombres.FirstOrDefault(nombre =>
            TextoNormalizado.Normalizar(nombre) == buscado);

        return oficial == null
            ? new ResultadoDepartamento(false, null)
            : new ResultadoDepartamento(true, oficial);
    }

    public static async Task<Ubicacione> ObtenerOCrearUbicacionAsync(
        ComunidadConectaScaffoldContext contexto,
        string direccion,
        string departamento,
        CancellationToken cancelacion = default)
    {
        var direccionLimpia = direccion.Trim();

        var existente = await contexto.Ubicaciones
            .FirstOrDefaultAsync(u =>
                u.Direccion == direccionLimpia &&
                u.Departamento == departamento,
                cancelacion);

        if (existente != null)
            return existente;

        var nueva = new Ubicacione
        {
            Direccion = direccionLimpia,
            Departamento = departamento
        };

        contexto.Ubicaciones.Add(nueva);

        return nueva;
    }

    public static string DescribirUbicacion(string? direccion, string? departamento)
    {
        var partes = new[] { direccion, departamento }
            .Where(parte => !string.IsNullOrWhiteSpace(parte))
            .Select(parte => parte!.Trim());

        var texto = string.Join(", ", partes);

        return texto.Length == 0 ? "Sin ubicación" : texto;
    }
}
