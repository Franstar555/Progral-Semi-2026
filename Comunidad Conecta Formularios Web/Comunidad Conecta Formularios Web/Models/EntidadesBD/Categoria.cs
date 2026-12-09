using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("CATEGORIAS")]
[Index("Nombre", Name = "UX_Categorias_Nombre", IsUnique = true)]
public partial class Categoria
{
    [Key]
    [Column("id_categoria")]
    public int IdCategoria { get; set; }

    [Column("nombre")]
    [StringLength(50)]
    [Unicode(false)]
    public string Nombre { get; set; } = null!;

    [Column("descripcion")]
    [StringLength(150)]
    [Unicode(false)]
    public string? Descripcion { get; set; }

    [Column("estado")]
    public bool? Estado { get; set; }

    [InverseProperty("IdCategoriaNavigation")]
    public virtual ICollection<Donacione> Donaciones { get; set; } = new List<Donacione>();

    [InverseProperty("IdCategoriaNavigation")]
    public virtual ICollection<OfertasAyudum> OfertasAyuda { get; set; } = new List<OfertasAyudum>();

    [InverseProperty("IdCategoriaNavigation")]
    public virtual ICollection<ReportesComunitario> ReportesComunitarios { get; set; } = new List<ReportesComunitario>();

    [InverseProperty("IdCategoriaNavigation")]
    public virtual ICollection<SolicitudesAyudum> SolicitudesAyuda { get; set; } = new List<SolicitudesAyudum>();
}
