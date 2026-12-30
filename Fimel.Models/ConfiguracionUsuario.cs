using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Fimel.Models
{
    public class ConfiguracionUsuario : LayerSuperType
    {
        public Usuarios Usuario { get; set; }
        public TimeSpan DuracionBloqueHorario { get; set; }
        public string? TokenPublico { get; set; }
        public int DiasAvisoPrevioControl { get; set; } = 5;
        public string? TituloProfesional { get; set; } = "Matrón/a";
        public int? MinAntHoras { get; set; }
        public int? MaxAntDias { get; set; }
        public string? Firma { get; set; }
        /// <summary>Enviar por correo la encuesta de opinión a los pacientes atendidos (desactivado por defecto).</summary>
        public bool EncuestaAutomatica { get; set; }
    }
}
