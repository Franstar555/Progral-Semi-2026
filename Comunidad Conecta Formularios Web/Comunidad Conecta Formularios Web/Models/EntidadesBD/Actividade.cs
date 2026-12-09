using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("ACTIVIDADES")]
public partial class Actividade
{
    [Key]
    [Column("id_actividad")]
    public int IdActividad { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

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

    [Column("fecha")]
    public DateOnly Fecha { get; set; }

    [Column("hora")]
    public TimeOnly Hora { get; set; }

    [Column("cupos")]
    public int Cupos { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [ForeignKey("IdUbicacion")]
    [InverseProperty("Actividades")]
    public virtual Ubicacione? IdUbicacionNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("Actividades")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }

    [InverseProperty("IdActividadNavigation")]
    public virtual ICollection<ParticipantesActividad> ParticipantesActividads { get; set; } = new List<ParticipantesActividad>();
}
