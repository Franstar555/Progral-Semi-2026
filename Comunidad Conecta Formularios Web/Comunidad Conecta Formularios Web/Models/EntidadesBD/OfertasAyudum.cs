using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("OFERTAS_AYUDA")]
public partial class OfertasAyudum
{
    [Key]
    [Column("id_oferta")]
    public int IdOferta { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

    [Column("id_categoria")]
    public int? IdCategoria { get; set; }

    [Column("id_ubicacion")]
    public int? IdUbicacion { get; set; }

    [Column("titulo")]
    [StringLength(100)]
    [Unicode(false)]
    public string Titulo { get; set; } = null!;

    [Column("descripcion")]
    [StringLength(500)]
    [Unicode(false)]
    public string Descripcion { get; set; } = null!;

    [Column("fecha_publicacion", TypeName = "datetime")]
    public DateTime? FechaPublicacion { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [InverseProperty("IdOfertaNavigation")]
    public virtual ICollection<Ayuda> Ayuda { get; set; } = new List<Ayuda>();

    [ForeignKey("IdCategoria")]
    [InverseProperty("OfertasAyuda")]
    public virtual Categoria? IdCategoriaNavigation { get; set; }

    [ForeignKey("IdUbicacion")]
    [InverseProperty("OfertasAyuda")]
    public virtual Ubicacione? IdUbicacionNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("OfertasAyuda")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
