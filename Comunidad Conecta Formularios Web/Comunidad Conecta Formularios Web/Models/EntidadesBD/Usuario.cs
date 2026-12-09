using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("USUARIOS")]
[Index("Correo", Name = "UQ__USUARIOS__2A586E0BE38885D4", IsUnique = true)]
public partial class Usuario
{
    [Key]
    [Column("id_usuario")]
    public int IdUsuario { get; set; }

    [Column("nombres")]
    [StringLength(50)]
    [Unicode(false)]
    public string Nombres { get; set; } = null!;

    [Column("apellidos")]
    [StringLength(50)]
    [Unicode(false)]
    public string Apellidos { get; set; } = null!;

    [Column("correo")]
    [StringLength(100)]
    [Unicode(false)]
    public string Correo { get; set; } = null!;

    [Column("contrasena")]
    [StringLength(255)]
    [Unicode(false)]
    public string Contrasena { get; set; } = null!;

    [Column("telefono")]
    [StringLength(15)]
    [Unicode(false)]
    public string? Telefono { get; set; }

    [Column("departamento")]
    [StringLength(50)]
    [Unicode(false)]
    public string? Departamento { get; set; }

    [Column("direccion")]
    [StringLength(150)]
    [Unicode(false)]
    public string? Direccion { get; set; }

    [Column("biografia")]
    [StringLength(1000)]
    [Unicode(false)]
    public string? Biografia { get; set; }

    [Column("foto")]
    [StringLength(255)]
    [Unicode(false)]
    public string? Foto { get; set; }

    [Column("rol")]
    [StringLength(20)]
    [Unicode(false)]
    public string? Rol { get; set; }

    [Column("fecha_registro", TypeName = "datetime")]
    public DateTime? FechaRegistro { get; set; }

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Actividade> Actividades { get; set; } = new List<Actividade>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Donacione> Donaciones { get; set; } = new List<Donacione>();

    [InverseProperty("IdUsuarioReceptorNavigation")]
    public virtual ICollection<Donacione> DonacionesRecibidas { get; set; } = new List<Donacione>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Mascota> Mascota { get; set; } = new List<Mascota>();

    [InverseProperty("IdEmisorNavigation")]
    public virtual ICollection<Mensaje> MensajeIdEmisorNavigations { get; set; } = new List<Mensaje>();

    [InverseProperty("IdReceptorNavigation")]
    public virtual ICollection<Mensaje> MensajeIdReceptorNavigations { get; set; } = new List<Mensaje>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<OfertasAyudum> OfertasAyuda { get; set; } = new List<OfertasAyudum>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ParticipantesActividad> ParticipantesActividads { get; set; } = new List<ParticipantesActividad>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ReportesComunitario> ReportesComunitarios { get; set; } = new List<ReportesComunitario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<SolicitudesAyudum> SolicitudesAyuda { get; set; } = new List<SolicitudesAyudum>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("IdUsuarios")]
    public virtual ICollection<Habilidade> IdHabilidads { get; set; } = new List<Habilidade>();
}
