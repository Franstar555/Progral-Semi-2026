using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("PARTICIPANTES_ACTIVIDAD")]
public partial class ParticipantesActividad
{
    [Key]
    [Column("id_participacion")]
    public int IdParticipacion { get; set; }

    [Column("id_actividad")]
    public int? IdActividad { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

    [Column("fecha_registro", TypeName = "datetime")]
    public DateTime? FechaRegistro { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [ForeignKey("IdActividad")]
    [InverseProperty("ParticipantesActividads")]
    public virtual Actividade? IdActividadNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("ParticipantesActividads")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
