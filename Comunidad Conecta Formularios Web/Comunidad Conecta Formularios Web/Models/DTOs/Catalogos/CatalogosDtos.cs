using System.ComponentModel.DataAnnotations;

namespace Comunidad_Conecta_Formularios_Web.Models.DTOs.Catalogos;

public class HabilidadGuardarDto
{
    [Required(ErrorMessage = "El nombre de la habilidad es obligatorio.")]
    [StringLength(50, ErrorMessage = "El nombre no puede superar los 50 caracteres.")]
    public string NombreHabilidad { get; set; } = string.Empty;
}

public class HabilidadRespuestaDto
{
    public int IdHabilidad { get; set; }
    public string NombreHabilidad { get; set; } = string.Empty;
    public int TotalUsuarios { get; set; }
}

public class UbicacionGuardarDto
{
    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [StringLength(150, ErrorMessage = "La dirección no puede superar los 150 caracteres.")]
    public string Direccion { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona un departamento.")]
    [StringLength(50)]
    public string Departamento { get; set; } = string.Empty;

    [Range(typeof(decimal), "-90", "90", ErrorMessage = "La latitud debe estar entre -90 y 90.")]
    public decimal? Latitud { get; set; }

    [Range(typeof(decimal), "-180", "180", ErrorMessage = "La longitud debe estar entre -180 y 180.")]
    public decimal? Longitud { get; set; }
}

public class UbicacionRespuestaDto
{
    public int IdUbicacion { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string? Departamento { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public int Solicitudes { get; set; }
    public int Ofertas { get; set; }
    public int Donaciones { get; set; }
    public int Mascotas { get; set; }
    public int Reportes { get; set; }
    public int Actividades { get; set; }
    public int TotalUsos { get; set; }
}

public class DepartamentoDto
{
    public int IdDepartamento { get; set; }
    public string Nombre { get; set; } = string.Empty;
}
