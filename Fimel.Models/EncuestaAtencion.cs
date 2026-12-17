using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fimel.Models
{
    /// <summary>
    /// Encuesta de opinión del paciente sobre una atención. Se crea al enviar el link (correo automático o link
    /// que comparte el profesional) y se completa cuando el paciente responde en /Opinion/{Token}.
    /// Si el paciente marca "anónimo" se borran los datos que lo identifican (paciente, consulta, nombre y correo).
    /// </summary>
    public class EncuestaAtencion : LayerSuperType
    {
        /// <summary>Token aleatorio del link público. Un link sirve para una sola respuesta.</summary>
        [MaxLength(64)]
        public string Token { get; set; } = string.Empty;

        public int IdProfesional { get; set; }
        public int? IdInstitucion { get; set; }
        public int? IdPaciente { get; set; }
        public int? IdConsulta { get; set; }

        /// <summary>Nombre con que se autocompleta el formulario (y, al responder sin anonimato, el nombre que dejó el paciente).</summary>
        [MaxLength(200)]
        public string? NombrePaciente { get; set; }
        [MaxLength(200)]
        public string? CorreoPaciente { get; set; }

        /// <summary>"Correo" (envío automático) o "Link" (lo compartió el profesional).</summary>
        [MaxLength(20)]
        public string Origen { get; set; } = OrigenLink;

        public DateTime FechaVencimiento { get; set; }
        public DateTime? FechaRespuesta { get; set; }

        /// <summary>Calificación general, 1 a 5 estrellas.</summary>
        public int? Calificacion { get; set; }
        /// <summary>¿Explicó claramente diagnóstico e indicaciones? "Si", "EnParte" o "No".</summary>
        [MaxLength(10)]
        public string? ExplicacionClara { get; set; }
        /// <summary>¿Lo atendieron a la hora?</summary>
        public bool? Puntualidad { get; set; }
        /// <summary>¿Recomendaría al profesional? 0 a 10.</summary>
        public int? Recomendacion { get; set; }
        [MaxLength(2000)]
        public string? Comentario { get; set; }
        public bool Anonimo { get; set; }

        [NotMapped]
        public Usuarios? Profesional { get; set; }
        [NotMapped]
        public Instituciones? Institucion { get; set; }

        public const string OrigenCorreo = "Correo";
        public const string OrigenLink = "Link";
        public const int DiasVigencia = 15;
    }

    /// <summary>Respuesta que envía el paciente desde la página pública.</summary>
    public class RespuestaEncuesta
    {
        public int Calificacion { get; set; }
        public string? ExplicacionClara { get; set; }
        public bool? Puntualidad { get; set; }
        public int? Recomendacion { get; set; }
        public string? Comentario { get; set; }
        public bool Anonimo { get; set; }
        public string? Nombre { get; set; }
    }

    /// <summary>Resumen de opiniones de un profesional (o de toda la institución) para la página "Opiniones".</summary>
    public class ResumenOpiniones
    {
        public int Total { get; set; }
        public double? Promedio { get; set; }
        /// <summary>Net Promoter Score: % que recomienda (9-10) menos % que no (0-6).</summary>
        public int? Nps { get; set; }
        public int? PorcentajeExplicacionClara { get; set; }
        public int? PorcentajePuntualidad { get; set; }
        public int EnviadasSinResponder { get; set; }
        public bool EncuestaAutomatica { get; set; }
        public List<OpinionItem> Opiniones { get; set; } = new();
        public List<Usuarios> Profesionales { get; set; } = new();
    }

    public class OpinionItem
    {
        public DateTime FechaRespuesta { get; set; }
        public string Profesional { get; set; } = string.Empty;
        public string? Paciente { get; set; }
        public bool Anonimo { get; set; }
        public string Origen { get; set; } = string.Empty;
        public int Calificacion { get; set; }
        public string? ExplicacionClara { get; set; }
        public bool? Puntualidad { get; set; }
        public int? Recomendacion { get; set; }
        public string? Comentario { get; set; }
    }
}
