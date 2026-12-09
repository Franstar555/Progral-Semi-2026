using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;

[Table("HABILIDADES")]
[Index("NombreHabilidad", Name = "UX_Habilidades_Nombre", IsUnique = true)]
public partial class Habilidade
{
    [Key]
    [Column("id_habilidad")]
    public int IdHabilidad { get; set; }

    [Column("nombre_habilidad")]
    [StringLength(50)]
    [Unicode(false)]
    public string NombreHabilidad { get; set; } = null!;

    [ForeignKey("IdHabilidad")]
    [InverseProperty("IdHabilidads")]
    public virtual ICollection<Usuario> IdUsuarios { get; set; } = new List<Usuario>();
}
