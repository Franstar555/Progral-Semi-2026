using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("DONACIONES")]
[Index("IdUsuario", Name = "IX_Donaciones_Usuario")]
public partial class Donacione
{
    [Key]
    [Column("id_donacion")]
    public int IdDonacion { get; set; }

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

    [Column("id_usuario_receptor")]
    public int? IdUsuarioReceptor { get; set; }

    [Column("fecha_reserva", TypeName = "datetime")]
    public DateTime? FechaReserva { get; set; }

    [Column("fecha_entrega", TypeName = "datetime")]
    public DateTime? FechaEntrega { get; set; }

    [ForeignKey("IdCategoria")]
    [InverseProperty("Donaciones")]
    public virtual Categoria? IdCategoriaNavigation { get; set; }

    [ForeignKey("IdUbicacion")]
    [InverseProperty("Donaciones")]
    public virtual Ubicacione? IdUbicacionNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("Donaciones")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }

    [ForeignKey("IdUsuarioReceptor")]
    [InverseProperty("DonacionesRecibidas")]
    public virtual Usuario? IdUsuarioReceptorNavigation { get; set; }
}
