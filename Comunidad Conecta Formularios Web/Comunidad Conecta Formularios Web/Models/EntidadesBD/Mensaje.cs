using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("MENSAJES")]
public partial class Mensaje
{
    [Key]
    [Column("id_mensaje")]
    public int IdMensaje { get; set; }

    [Column("id_emisor")]
    public int? IdEmisor { get; set; }

    [Column("id_receptor")]
    public int? IdReceptor { get; set; }

    [Column("mensaje")]
    [StringLength(1000)]
    [Unicode(false)]
    public string Mensaje1 { get; set; } = null!;

    [Column("fecha", TypeName = "datetime")]
    public DateTime? Fecha { get; set; }

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [ForeignKey("IdEmisor")]
    [InverseProperty("MensajeIdEmisorNavigations")]
    public virtual Usuario? IdEmisorNavigation { get; set; }

    [ForeignKey("IdReceptor")]
    [InverseProperty("MensajeIdReceptorNavigations")]
    public virtual Usuario? IdReceptorNavigation { get; set; }
}
