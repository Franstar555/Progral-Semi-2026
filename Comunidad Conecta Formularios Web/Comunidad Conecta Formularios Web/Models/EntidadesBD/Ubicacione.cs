using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("UBICACIONES")]
public partial class Ubicacione
{
    [Key]
    [Column("id_ubicacion")]
    public int IdUbicacion { get; set; }

    [Column("direccion")]
    [StringLength(150)]
    [Unicode(false)]
    public string Direccion { get; set; } = null!;

    [Column("departamento")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Departamento { get; set; }

    [Column("latitud", TypeName = "decimal(10, 7)")]
    public decimal? Latitud { get; set; }

    [Column("longitud", TypeName = "decimal(10, 7)")]
    public decimal? Longitud { get; set; }

    [InverseProperty("IdUbicacionNavigation")]
    public virtual ICollection<Actividade> Actividades { get; set; } = new List<Actividade>();

    [InverseProperty("IdUbicacionNavigation")]
    public virtual ICollection<Donacione> Donaciones { get; set; } = new List<Donacione>();

    [InverseProperty("IdUbicacionNavigation")]
    public virtual ICollection<Mascota> Mascota { get; set; } = new List<Mascota>();

    [InverseProperty("IdUbicacionNavigation")]
    public virtual ICollection<OfertasAyudum> OfertasAyuda { get; set; } = new List<OfertasAyudum>();

    [InverseProperty("IdUbicacionNavigation")]
    public virtual ICollection<ReportesComunitario> ReportesComunitarios { get; set; } = new List<ReportesComunitario>();

    [InverseProperty("IdUbicacionNavigation")]
    public virtual ICollection<SolicitudesAyudum> SolicitudesAyuda { get; set; } = new List<SolicitudesAyudum>();
}
