using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("SOLICITUDES_AYUDA")]
[Index("IdUsuario", Name = "IX_Solicitudes_Usuario")]
public partial class SolicitudesAyudum
{
    [Key]
    [Column("id_solicitud")]
    public int IdSolicitud { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

    [Column("id_categoria")]
    public int? IdCategoria { get; set; }

    [Column("id_departamento")]
    public int? IdDepartamento { get; set; }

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

    [Column("prioridad")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Prioridad { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [InverseProperty("IdSolicitudNavigation")]
    public virtual ICollection<Ayuda> Ayuda { get; set; } = new List<Ayuda>();

    [ForeignKey("IdCategoria")]
    [InverseProperty("SolicitudesAyuda")]
    public virtual Categoria? IdCategoriaNavigation { get; set; }

    [ForeignKey("IdDepartamento")]
    [InverseProperty("SolicitudesAyuda")]
    public virtual Departamento? IdDepartamentoNavigation { get; set; }

    [ForeignKey("IdUbicacion")]
    [InverseProperty("SolicitudesAyuda")]
    public virtual Ubicacione? IdUbicacionNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("SolicitudesAyuda")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
