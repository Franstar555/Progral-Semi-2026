using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("DEPARTAMENTOS")]
public partial class Departamento
{
    [Key]
    [Column("id_departamento")]
    public int IdDepartamento { get; set; }

    [Column("nombre")]
    [StringLength(50)]
    [Unicode(false)]
    public string Nombre { get; set; } = string.Empty;

    [InverseProperty("IdDepartamentoNavigation")]
    public virtual ICollection<SolicitudesAyudum> SolicitudesAyuda { get; set; } = new List<SolicitudesAyudum>();
}
