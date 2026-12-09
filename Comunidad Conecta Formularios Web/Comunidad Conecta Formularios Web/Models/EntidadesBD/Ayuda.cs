using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("AYUDAS")]
public partial class Ayuda
{
    [Key]
    [Column("id_ayuda")]
    public int IdAyuda { get; set; }

    [Column("id_solicitud")]
    public int? IdSolicitud { get; set; }

    [Column("id_oferta")]
    public int? IdOferta { get; set; }

    [Column("fecha", TypeName = "datetime")]
    public DateTime? Fecha { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [ForeignKey("IdOferta")]
    [InverseProperty("Ayuda")]
    public virtual OfertasAyudum? IdOfertaNavigation { get; set; }

    [ForeignKey("IdSolicitud")]
    [InverseProperty("Ayuda")]
    public virtual SolicitudesAyudum? IdSolicitudNavigation { get; set; }
}
