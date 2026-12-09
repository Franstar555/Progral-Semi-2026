using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("MASCOTAS")]
[Index("IdUsuario", Name = "IX_Mascotas_Usuario")]
public partial class Mascota
{
    [Key]
    [Column("id_mascota")]
    public int IdMascota { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

    [Column("id_ubicacion")]
    public int? IdUbicacion { get; set; }

    [Column("nombre")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Nombre { get; set; }

    [Column("tipo")]
    [StringLength(30)]
    [Unicode(false)]
    public string Tipo { get; set; } = null!;

    [Column("raza")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Raza { get; set; }

    [Column("color")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Color { get; set; }

    [Column("descripcion")]
    [StringLength(500)]
    [Unicode(false)]
    public string? Descripcion { get; set; }

    [Column("foto")]
    [StringLength(255)]
    [Unicode(false)]
    public string? Foto { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [Column("fecha_reporte", TypeName = "datetime")]
    public DateTime? FechaReporte { get; set; }

    [ForeignKey("IdUbicacion")]
    [InverseProperty("Mascota")]
    public virtual Ubicacione? IdUbicacionNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("Mascota")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
