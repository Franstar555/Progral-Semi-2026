using System.ComponentModel.DataAnnotations;

namespace Comunidad_Conecta_Formularios_Web.Models.DTOs.Donaciones
{
    public class DonacionGuardarDto
    {
        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string Titulo { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int? IdCategoria { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int? IdUsuario { get; set; }

        public int? IdUbicacion { get; set; }

        public DateTime? FechaPublicacion { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 5)]
        public string Descripcion { get; set; } = string.Empty;
    }
}
