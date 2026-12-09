namespace Comunidad_Conecta_Formularios_Web.Models.DTOs.Categorias;

public class CategoriaRespuestaDto
{
    public int IdCategoria { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public bool? Estado { get; set; }
}