using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("REPORTES_COMUNITARIOS")]
public partial class ReportesComunitario
{
    [Key]
    [Column("id_reporte")]
    public int IdReporte { get; set; }

    [Column("id_usuario")]
    public int? IdUsuario { get; set; }

    [Column("id_categoria")]
    public int? IdCategoria { get; set; }

    [Column("id_ubicacion")]
    public int? IdUbicacion { get; set; }

    [Column("descripcion")]
    [StringLength(500)]
    [Unicode(false)]
    public string Descripcion { get; set; } = null!;

    [Column("estado")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Estado { get; set; }

    [Column("fecha", TypeName = "datetime")]
    public DateTime? Fecha { get; set; }

    [Column("fecha_resolucion", TypeName = "datetime")]
    public DateTime? FechaResolucion { get; set; }

    [ForeignKey("IdCategoria")]
    [InverseProperty("ReportesComunitarios")]
    public virtual Categoria? IdCategoriaNavigation { get; set; }

    [ForeignKey("IdUbicacion")]
    [InverseProperty("ReportesComunitarios")]
    public virtual Ubicacione? IdUbicacionNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("ReportesComunitarios")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
