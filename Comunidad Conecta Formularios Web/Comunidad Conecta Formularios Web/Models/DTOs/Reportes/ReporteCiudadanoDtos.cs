using System.ComponentModel.DataAnnotations;

namespace Comunidad_Conecta_Formularios_Web.Models.DTOs.Reportes;

public class ReporteCiudadanoGuardarDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una categoría.")]
    public int IdCategoria { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un departamento.")]
    public int IdDepartamento { get; set; }

    [Required(ErrorMessage = "Indica la dirección o referencia del lugar.")]
    [StringLength(150, ErrorMessage = "La dirección no puede superar los 150 caracteres.")]
    public string Direccion { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe la situación que deseas reportar.")]
    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    public string Descripcion { get; set; } = string.Empty;
}

public class ReporteCiudadanoRespuestaDto
{
    public int IdReporte { get; set; }
    public int? IdCategoria { get; set; }
    public int? IdDepartamento { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime? Fecha { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public bool PuedeEditar { get; set; }
}
