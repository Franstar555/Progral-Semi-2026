using System.ComponentModel.DataAnnotations;

namespace Comunidad_Conecta_Formularios_Web.Models.DTOs.Categorias;

public class CategoriaGuardarDto
{
    [Required(ErrorMessage = "El nombre de la categoría es obligatorio.")]
    [StringLength(50, ErrorMessage = "El nombre no puede superar los 50 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "La descripción no puede superar los 150 caracteres.")]
    public string? Descripcion { get; set; }

    public bool? Estado { get; set; }
}