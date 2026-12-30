using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Fimel.Models
{
    public class FimelDbContext : DbContext, IDataProtectionKeyContext
    {
        public FimelDbContext(DbContextOptions<FimelDbContext> options) : base(options) { }

        public DbSet<Consultas> Consultas { get; set; }
        public DbSet<Pacientes> Pacientes { get; set; }
        public DbSet<Usuarios> Usuarios { get; set; }
        public DbSet<Reservas> Reservas { get; set; }
        public DbSet<parExamenes> parExamenes { get; set; }
        public DbSet<parEspecialidades> parEspecialidades { get; set; }
        public DbSet<Instituciones> Instituciones { get; set; }
        public DbSet<parTiposConsultas> parTiposConsultas { get; set; }
        public DbSet<Bitacoras> Bitacoras { get; set; }
        public DbSet<Perfiles> Perfiles { get; set; }
        public DbSet<Documentos> Documentos { get; set; }
        public DbSet<BitacoraMensajerias> BitacoraMensajerias { get; set; }
        public DbSet<Config> Config { get; set; }
        public DbSet<HorarioAtencion> HorariosAtencion { get; set; }
        public DbSet<HorarioEspecifico> HorariosEspecificos { get; set; }
        public DbSet<HorarioBloqueado> HorariosBloqueados { get; set; }
        public DbSet<Cita> Citas { get; set; }
        public DbSet<ConfiguracionUsuario> ConfiguracionesUsuario { get; set; }
        // Claves de Data Protection del Site (cifran la cookie de sesión); persistidas para sobrevivir reciclajes del app pool
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }
        public DbSet<PlantillaConsulta> PlantillasConsulta { get; set; }
        public DbSet<ExamenPaciente> ExamenesPaciente { get; set; }
        public DbSet<PlantillaInforme> PlantillasInforme { get; set; }
        public DbSet<PlantillaCampo> PlantillasCampo { get; set; }
        public DbSet<InformeGenerado> InformesGenerados { get; set; }
        public DbSet<InformeCampoValor> InformesCampoValor { get; set; }
        public DbSet<DictadoSesion> DictadoSesiones { get; set; }
        public DbSet<CategoriaFinanciera> CategoriasFinancieras { get; set; }
        public DbSet<MovimientoFinanciero> MovimientosFinancieros { get; set; }
        public DbSet<CategoriaExamen> CategoriasExamen { get; set; }
        public DbSet<TipoExamen> TiposExamen { get; set; }
        public DbSet<Recordatorio> Recordatorios { get; set; }
        public DbSet<Modulos> Modulos { get; set; }
        public DbSet<ModuloPerfil> ModuloPerfil { get; set; }
        public DbSet<UsuarioPerfil> UsuarioPerfil { get; set; }
        public DbSet<TipoConsulta> TiposConsulta { get; set; }
        public DbSet<PlanSuscripcion> PlanesSuscripcion { get; set; }
        public DbSet<SuscripcionUsuario> SuscripcionesUsuario { get; set; }
        public DbSet<PagoSuscripcion> PagosSuscripcion { get; set; }
        public DbSet<ConsentimientoFirma> ConsentimientosFirma { get; set; }
        public DbSet<EncuestaAtencion> EncuestasAtencion { get; set; }
        public DbSet<PerfilPublico> PerfilesPublicos { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Consultas>().ToTable("Consultas");
            modelBuilder.Entity<Pacientes>().ToTable("Pacientes");
            modelBuilder.Entity<Pacientes>().HasIndex(p => new { p.IdInstitucion, p.Rut });
            modelBuilder.Entity<Usuarios>().ToTable("Usuarios", t => t.ExcludeFromMigrations());

            modelBuilder.Entity<Usuarios>()
                 .HasOne(u => u.Perfil)
                 .WithMany() // Si Perfiles no tiene ICollection<Usuarios>
                 .HasForeignKey(u => u.IdPerfil)
                 .HasPrincipalKey(p => p.Id);

            modelBuilder.Entity<Reservas>().ToTable("Reservas", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<parExamenes>().ToTable("parExamenes", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<parEspecialidades>().ToTable("parEspecialidades", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<Instituciones>().ToTable("Instituciones");
            modelBuilder.Entity<parTiposConsultas>().ToTable("parTiposConsultas", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<Bitacoras>().ToTable("Bitacoras", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<Perfiles>().ToTable("Perfiles", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<Documentos>().ToTable("Documentos", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<BitacoraMensajerias>().ToTable("BitacoraMensajerias", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<Config>().ToTable("Config", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<HorarioAtencion>().ToTable("HorariosAtencion", t => t.ExcludeFromMigrations());
            modelBuilder.Entity<HorarioEspecifico>().ToTable("HorariosEspecificos");
            modelBuilder.Entity<HorarioBloqueado>().ToTable("HorariosBloqueados");
            modelBuilder.Entity<Cita>().ToTable("Citas");
            // Link público de la videoconsulta del paciente: se busca por token
            modelBuilder.Entity<Cita>().HasIndex(x => x.VideoToken).IsUnique().HasFilter("[VideoToken] IS NOT NULL");
            modelBuilder.Entity<ConfiguracionUsuario>().ToTable("ConfiguracionesUsuario");
            modelBuilder.Entity<PlantillaConsulta>().ToTable("PlantillasConsulta");
            modelBuilder.Entity<ExamenPaciente>().ToTable("ExamenesPaciente");
            modelBuilder.Entity<PlantillaInforme>().ToTable("PlantillasInforme");
            modelBuilder.Entity<PlantillaCampo>().ToTable("PlantillasCampo");
            modelBuilder.Entity<InformeGenerado>().ToTable("InformesGenerados");
            modelBuilder.Entity<InformeCampoValor>().ToTable("InformesCampoValor");
            modelBuilder.Entity<DictadoSesion>().ToTable("DictadoSesiones");
            modelBuilder.Entity<CategoriaFinanciera>().ToTable("CategoriasFinancieras");
            modelBuilder.Entity<MovimientoFinanciero>().ToTable("MovimientosFinancieros");
            modelBuilder.Entity<CategoriaExamen>().ToTable("CategoriasExamen");
            modelBuilder.Entity<TipoExamen>().ToTable("TiposExamen");
            modelBuilder.Entity<TipoExamen>()
                .HasOne(t => t.Categoria)
                .WithMany(c => c.TiposExamen)
                .HasForeignKey(t => t.CategoriaExamenId);
            modelBuilder.Entity<Recordatorio>().ToTable("Recordatorios");
            modelBuilder.Entity<EncuestaAtencion>().ToTable("EncuestasAtencion");
            modelBuilder.Entity<EncuestaAtencion>().HasIndex(x => x.Token).IsUnique();
            modelBuilder.Entity<EncuestaAtencion>().HasIndex(x => new { x.IdProfesional, x.FechaRespuesta });
            modelBuilder.Entity<EncuestaAtencion>().HasIndex(x => new { x.IdInstitucion, x.FechaRespuesta });
            modelBuilder.Entity<PerfilPublico>().ToTable("PerfilesPublicos");
            modelBuilder.Entity<PerfilPublico>().HasIndex(x => x.Slug).IsUnique();
            modelBuilder.Entity<PerfilPublico>().HasIndex(x => x.IdUsuario).IsUnique();
            modelBuilder.Entity<PerfilPublico>().HasIndex(x => new { x.Publicado, x.Comuna });

            modelBuilder.Entity<Modulos>().ToTable("Modulos");

            modelBuilder.Entity<ModuloPerfil>().ToTable("ModuloPerfil");
            modelBuilder.Entity<ModuloPerfil>()
                .HasOne(mp => mp.Modulo)
                .WithMany()
                .HasForeignKey(mp => mp.ModuloId);
            modelBuilder.Entity<ModuloPerfil>()
                .HasOne(mp => mp.Perfil)
                .WithMany()
                .HasForeignKey(mp => mp.PerfilId)
                .HasPrincipalKey(p => p.Id);

            modelBuilder.Entity<UsuarioPerfil>().ToTable("UsuarioPerfil");
            modelBuilder.Entity<UsuarioPerfil>()
                .HasOne(up => up.Usuario)
                .WithMany()
                .HasForeignKey(up => up.UsuarioId)
                .HasPrincipalKey(u => u.Id);
            modelBuilder.Entity<UsuarioPerfil>()
                .HasOne(up => up.Perfil)
                .WithMany()
                .HasForeignKey(up => up.PerfilId)
                .HasPrincipalKey(p => p.Id);

            modelBuilder.Entity<TipoConsulta>().ToTable("TipoConsulta");

            modelBuilder.Entity<PlanSuscripcion>().ToTable("PlanesSuscripcion");
            modelBuilder.Entity<PlanSuscripcion>().Property(p => p.CodigoFlow).HasMaxLength(100);
            modelBuilder.Entity<PlanSuscripcion>().HasIndex(p => p.CodigoFlow).IsUnique();

            modelBuilder.Entity<SuscripcionUsuario>().ToTable("SuscripcionesUsuario");
            modelBuilder.Entity<SuscripcionUsuario>().Property(s => s.Estado).HasMaxLength(20);
            modelBuilder.Entity<SuscripcionUsuario>().Property(s => s.FlowCustomerId).HasMaxLength(100);
            modelBuilder.Entity<SuscripcionUsuario>().Property(s => s.FlowSubscriptionId).HasMaxLength(100);
            modelBuilder.Entity<SuscripcionUsuario>().HasIndex(s => s.IdUsuario);
            modelBuilder.Entity<SuscripcionUsuario>().HasIndex(s => s.FlowCustomerId);

            modelBuilder.Entity<PagoSuscripcion>().ToTable("PagosSuscripcion");
            modelBuilder.Entity<PagoSuscripcion>().HasIndex(p => p.FlowInvoiceId).IsUnique();

            modelBuilder.Entity<ConsentimientoFirma>().ToTable("ConsentimientosFirma");
            modelBuilder.Entity<ConsentimientoFirma>().Property(c => c.Token).HasMaxLength(64);
            modelBuilder.Entity<ConsentimientoFirma>().HasIndex(c => c.Token).IsUnique();
            modelBuilder.Entity<ConsentimientoFirma>().HasIndex(c => c.IdPaciente);
            modelBuilder.Entity<ConsentimientoFirma>().Property(c => c.TipoConsentimiento).HasMaxLength(40);
            modelBuilder.Entity<ConsentimientoFirma>().Property(c => c.Estado).HasMaxLength(20);
            modelBuilder.Entity<ConsentimientoFirma>().Property(c => c.TipoFirmante).HasMaxLength(20);
            modelBuilder.Entity<ConsentimientoFirma>().Property(c => c.IpFirma).HasMaxLength(64);
            modelBuilder.Entity<ConsentimientoFirma>().Property(c => c.HashDocumento).HasMaxLength(64);
        }
    }
}
