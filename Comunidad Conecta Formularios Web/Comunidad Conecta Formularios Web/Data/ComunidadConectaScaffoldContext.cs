using System;
using System.Collections.Generic;
using Comunidad_Conecta_Formularios_Web.Models.EntidadesBD;
using Microsoft.EntityFrameworkCore;

namespace Comunidad_Conecta_Formularios_Web.Data;

public partial class ComunidadConectaScaffoldContext : DbContext
{
    public ComunidadConectaScaffoldContext(DbContextOptions<ComunidadConectaScaffoldContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Actividade> Actividades { get; set; }

    public virtual DbSet<Ayuda> Ayudas { get; set; }

    public virtual DbSet<Categoria> Categorias { get; set; }

    public virtual DbSet<Departamento> Departamentos { get; set; }

    public virtual DbSet<Donacione> Donaciones { get; set; }

    public virtual DbSet<Habilidade> Habilidades { get; set; }

    public virtual DbSet<Mascota> Mascotas { get; set; }

    public virtual DbSet<Mensaje> Mensajes { get; set; }

    public virtual DbSet<OfertasAyudum> OfertasAyuda { get; set; }

    public virtual DbSet<ParticipantesActividad> ParticipantesActividads { get; set; }

    public virtual DbSet<ReportesComunitario> ReportesComunitarios { get; set; }

    public virtual DbSet<SolicitudesAyudum> SolicitudesAyuda { get; set; }

    public virtual DbSet<Ubicacione> Ubicaciones { get; set; }

    public virtual DbSet<Usuario> Usuarios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Actividade>(entity =>
        {
            entity.HasKey(e => e.IdActividad).HasName("PK__ACTIVIDA__DCD3488350633E52");

            entity.Property(e => e.Estado).HasDefaultValue("Programada");

            entity.HasOne(d => d.IdUbicacionNavigation).WithMany(p => p.Actividades).HasConstraintName("FK__ACTIVIDAD__id_ub__14270015");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Actividades).HasConstraintName("FK__ACTIVIDAD__id_us__1332DBDC");
        });

        modelBuilder.Entity<Ayuda>(entity =>
        {
            entity.HasKey(e => e.IdAyuda).HasName("PK__AYUDAS__7CD934E8D5472D77");

            entity.Property(e => e.Estado).HasDefaultValue("En proceso");
            entity.Property(e => e.Fecha).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdOfertaNavigation).WithMany(p => p.Ayuda).HasConstraintName("FK__AYUDAS__id_ofert__7B5B524B");

            entity.HasOne(d => d.IdSolicitudNavigation).WithMany(p => p.Ayuda).HasConstraintName("FK__AYUDAS__id_solic__7A672E12");
        });

        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.HasKey(e => e.IdCategoria).HasName("PK__CATEGORI__CD54BC5AB8973007");

            entity.Property(e => e.Estado).HasDefaultValue(true);
        });

        modelBuilder.Entity<Departamento>(entity =>
        {
            entity.HasKey(e => e.IdDepartamento);
            entity.HasIndex(e => e.Nombre).IsUnique().HasDatabaseName("UQ_DEPARTAMENTOS_Nombre");
        });

        modelBuilder.Entity<Donacione>(entity =>
        {
            entity.HasKey(e => e.IdDonacion).HasName("PK__DONACION__931F75CC5B06B7D2");

            entity.Property(e => e.Estado).HasDefaultValue("Disponible");
            entity.Property(e => e.FechaPublicacion).HasDefaultValueSql("(getdate())");

            entity.HasIndex(e => new { e.IdUsuarioReceptor, e.Estado })
                .HasDatabaseName("IX_Donaciones_Receptor_Estado")
                .HasFilter("[id_usuario_receptor] IS NOT NULL");

            entity.HasOne(d => d.IdCategoriaNavigation).WithMany(p => p.Donaciones).HasConstraintName("FK__DONACIONE__id_ca__01142BA1");

            entity.HasOne(d => d.IdUbicacionNavigation).WithMany(p => p.Donaciones).HasConstraintName("FK__DONACIONE__id_ub__02084FDA");

            entity.HasOne(d => d.IdUsuarioNavigation)
                .WithMany(p => p.Donaciones)
                .HasForeignKey(d => d.IdUsuario)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK__DONACIONE__id_us__00200768");

            entity.HasOne(d => d.IdUsuarioReceptorNavigation)
                .WithMany(p => p.DonacionesRecibidas)
                .HasForeignKey(d => d.IdUsuarioReceptor)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_DONACIONES_USUARIO_RECEPTOR");
        });

        modelBuilder.Entity<Habilidade>(entity =>
        {
            entity.HasKey(e => e.IdHabilidad).HasName("PK__HABILIDA__B3A69DAE518BCF16");
        });

        modelBuilder.Entity<Mascota>(entity =>
        {
            entity.HasKey(e => e.IdMascota).HasName("PK__MASCOTAS__6F037352EDBB69CB");

            entity.Property(e => e.Estado).HasDefaultValue("Perdida");
            entity.Property(e => e.FechaReporte).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdUbicacionNavigation).WithMany(p => p.Mascota).HasConstraintName("FK__MASCOTAS__id_ubi__07C12930");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Mascota).HasConstraintName("FK__MASCOTAS__id_usu__06CD04F7");
        });

        modelBuilder.Entity<Mensaje>(entity =>
        {
            entity.HasKey(e => e.IdMensaje).HasName("PK__MENSAJES__5B37C7F627592E68");

            entity.Property(e => e.Estado).HasDefaultValue("Enviado");
            entity.Property(e => e.Fecha).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdEmisorNavigation).WithMany(p => p.MensajeIdEmisorNavigations).HasConstraintName("FK__MENSAJES__id_emi__1DB06A4F");

            entity.HasOne(d => d.IdReceptorNavigation).WithMany(p => p.MensajeIdReceptorNavigations).HasConstraintName("FK__MENSAJES__id_rec__1EA48E88");
        });

        modelBuilder.Entity<OfertasAyudum>(entity =>
        {
            entity.HasKey(e => e.IdOferta).HasName("PK__OFERTAS___2B7BF92F4DB15EB5");

            entity.Property(e => e.Estado).HasDefaultValue("Disponible");
            entity.Property(e => e.FechaPublicacion).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdCategoriaNavigation).WithMany(p => p.OfertasAyuda).HasConstraintName("FK__OFERTAS_A__id_ca__74AE54BC");

            entity.HasOne(d => d.IdUbicacionNavigation).WithMany(p => p.OfertasAyuda).HasConstraintName("FK__OFERTAS_A__id_ub__75A278F5");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.OfertasAyuda).HasConstraintName("FK__OFERTAS_A__id_us__73BA3083");
        });

        modelBuilder.Entity<ParticipantesActividad>(entity =>
        {
            entity.HasKey(e => e.IdParticipacion).HasName("PK__PARTICIP__E42D0FE014A7C0BC");

            entity.HasIndex(e => new { e.IdActividad, e.IdUsuario })
                .IsUnique()
                .HasDatabaseName("UX_Participantes_Actividad_Usuario")
                .HasFilter("[id_actividad] IS NOT NULL AND [id_usuario] IS NOT NULL");

            entity.Property(e => e.Estado).HasDefaultValue("Inscrito");
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdActividadNavigation).WithMany(p => p.ParticipantesActividads).HasConstraintName("FK__PARTICIPA__id_ac__17F790F9");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ParticipantesActividads).HasConstraintName("FK__PARTICIPA__id_us__18EBB532");
        });

        modelBuilder.Entity<ReportesComunitario>(entity =>
        {
            entity.HasKey(e => e.IdReporte).HasName("PK__REPORTES__87E4F5CBA0F06A22");

            entity.Property(e => e.Estado).HasDefaultValue("Pendiente");
            entity.Property(e => e.Fecha).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.IdCategoriaNavigation).WithMany(p => p.ReportesComunitarios).HasConstraintName("FK__REPORTES___id_ca__0D7A0286");

            entity.HasOne(d => d.IdUbicacionNavigation).WithMany(p => p.ReportesComunitarios).HasConstraintName("FK__REPORTES___id_ub__0E6E26BF");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ReportesComunitarios).HasConstraintName("FK__REPORTES___id_us__0C85DE4D");
        });

        modelBuilder.Entity<SolicitudesAyudum>(entity =>
        {
            entity.HasKey(e => e.IdSolicitud).HasName("PK__SOLICITU__5C0C31F310218F4E");

            entity.Property(e => e.Estado).HasDefaultValue("Pendiente");
            entity.Property(e => e.FechaPublicacion).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Prioridad).HasDefaultValue("Media");

            entity.HasOne(d => d.IdCategoriaNavigation).WithMany(p => p.SolicitudesAyuda).HasConstraintName("FK__SOLICITUD__id_ca__6D0D32F4");

            entity.HasOne(d => d.IdDepartamentoNavigation).WithMany(p => p.SolicitudesAyuda).HasForeignKey(d => d.IdDepartamento).HasConstraintName("FK_Solicitudes_Departamentos");

            entity.HasOne(d => d.IdUbicacionNavigation).WithMany(p => p.SolicitudesAyuda).HasConstraintName("FK__SOLICITUD__id_ub__6E01572D");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SolicitudesAyuda).HasConstraintName("FK__SOLICITUD__id_us__6C190EBB");
        });

        modelBuilder.Entity<Ubicacione>(entity =>
        {
            entity.HasKey(e => e.IdUbicacion).HasName("PK__UBICACIO__81BAA59168AC3C9F");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("PK__USUARIOS__4E3E04AD822F2E79");

            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Rol).HasDefaultValue("Ciudadano");

            entity.HasMany(d => d.IdHabilidads).WithMany(p => p.IdUsuarios)
                .UsingEntity<Dictionary<string, object>>(
                    "UsuarioHabilidade",
                    r => r.HasOne<Habilidade>().WithMany()
                        .HasForeignKey("IdHabilidad")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__USUARIO_H__id_ha__6477ECF3"),
                    l => l.HasOne<Usuario>().WithMany()
                        .HasForeignKey("IdUsuario")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__USUARIO_H__id_us__6383C8BA"),
                    j =>
                    {
                        j.HasKey("IdUsuario", "IdHabilidad").HasName("PK__USUARIO___B5046D771E4CCC7A");
                        j.ToTable("USUARIO_HABILIDADES");
                        j.IndexerProperty<int>("IdUsuario").HasColumnName("id_usuario");
                        j.IndexerProperty<int>("IdHabilidad").HasColumnName("id_habilidad");
                    });
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
