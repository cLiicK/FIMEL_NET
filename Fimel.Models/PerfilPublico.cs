using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fimel.Models
{
    /// <summary>
    /// Perfil público del profesional (fimel.cl/p/{Slug}) y su ficha en el directorio. Lo tienen tanto los profesionales
    /// del plan gratuito (perfil "Profesional gratuito", que se registran solos) como los de la cuenta completa.
    /// </summary>
    public class PerfilPublico : LayerSuperType
    {
        public int IdUsuario { get; set; }

        /// <summary>Parte final de la URL pública: minúsculas, números y guiones.</summary>
        [MaxLength(80)]
        public string Slug { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? NombreMostrar { get; set; }
        /// <summary>Profesión o título, p.ej. "Matrona", "Psicóloga".</summary>
        [MaxLength(100)]
        public string? Profesion { get; set; }
        [MaxLength(200)]
        public string? Especialidad { get; set; }
        [MaxLength(4000)]
        public string? Descripcion { get; set; }
        [MaxLength(2000)]
        public string? Formacion { get; set; }
        /// <summary>Temas o motivos de consulta que atiende, separados por coma.</summary>
        [MaxLength(1000)]
        public string? Temas { get; set; }
        /// <summary>A quién atiende, p.ej. "Adultos, adolescentes".</summary>
        [MaxLength(200)]
        public string? AtiendeA { get; set; }
        public bool Presencial { get; set; } = true;
        public bool Online { get; set; }

        [MaxLength(100)]
        public string? Region { get; set; }
        [MaxLength(100)]
        public string? Comuna { get; set; }
        [MaxLength(300)]
        public string? Direccion { get; set; }
        [MaxLength(30)]
        public string? Telefono { get; set; }
        [MaxLength(200)]
        public string? EmailContacto { get; set; }
        [MaxLength(300)]
        public string? FormasPago { get; set; }

        /// <summary>Prestaciones en JSON: lista de <see cref="PrestacionPerfil"/>.</summary>
        public string? Prestaciones { get; set; }

        /// <summary>Foto JPEG en Base64, reducida en el navegador a 400 px.</summary>
        public string? Foto { get; set; }

        /// <summary>Visible en /p/{Slug} y en el directorio.</summary>
        public bool Publicado { get; set; } = true;

        /// <summary>Token del correo de confirmación del registro gratuito (se borra al confirmar).</summary>
        [MaxLength(64)]
        public string? TokenConfirmacion { get; set; }
        /// <summary>El profesional gratuito pidió la cuenta completa.</summary>
        public DateTime? FechaSolicitudPlanCompleto { get; set; }
        public DateTime? FechaActualizacion { get; set; }

        [NotMapped]
        public double? PromedioCalificacion { get; set; }
        [NotMapped]
        public int TotalOpiniones { get; set; }
        /// <summary>URL de agenda en línea (solo cuenta completa con agenda pública configurada).</summary>
        [NotMapped]
        public string? TokenAgenda { get; set; }
        [NotMapped]
        public bool EsGratuito { get; set; }
        [NotMapped]
        public bool TieneFoto { get; set; }
        [NotMapped]
        public Usuarios? Usuario { get; set; }
    }

    public class PrestacionPerfil
    {
        public string Nombre { get; set; } = string.Empty;
        /// <summary>"Presencial", "Online" o "Ambas".</summary>
        public string? Modalidad { get; set; }
        public int? PrecioDesde { get; set; }
        public int? PrecioHasta { get; set; }
        public string? Detalle { get; set; }
    }

    /// <summary>Respuesta de las operaciones de perfil: el APIClient no lee el texto de un BadRequest, así que el mensaje viaja aquí.</summary>
    public class ResultadoApi
    {
        public bool Ok { get; set; }
        public string? Mensaje { get; set; }
        public int? Id { get; set; }
        public string? Dato { get; set; }
    }

    /// <summary>Opinión tal como se muestra en el perfil público.</summary>
    public class OpinionPublica
    {
        public string Autor { get; set; } = string.Empty;
        public bool Verificada { get; set; }
        public int Calificacion { get; set; }
        public string? Comentario { get; set; }
        public DateTime Fecha { get; set; }
    }

    /// <summary>Visitante que pide dejar su opinión desde el perfil público.</summary>
    public class SolicitudOpinionPublica
    {
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>Datos del formulario de registro gratuito.</summary>
    public class RegistroProfesional
    {
        public string Nombres { get; set; } = string.Empty;
        public string ApellidoPaterno { get; set; } = string.Empty;
        public string? ApellidoMaterno { get; set; }
        public int? Rut { get; set; }
        public string? Dv { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string Profesion { get; set; } = string.Empty;
        public string? Especialidad { get; set; }
        public string? Region { get; set; }
        public string? Comuna { get; set; }
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Fila del listado de Administración de profesionales gratuitos.</summary>
    public class ProfesionalGratuitoItem
    {
        public int IdUsuario { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Rut { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? Profesion { get; set; }
        public string? Especialidad { get; set; }
        public string? Region { get; set; }
        public string? Comuna { get; set; }
        public string? Slug { get; set; }
        public DateTime? FechaRegistro { get; set; }
        public bool CorreoConfirmado { get; set; }
        public DateTime? FechaSolicitudPlanCompleto { get; set; }
        public int TotalOpiniones { get; set; }
        public double? Promedio { get; set; }
    }
}
