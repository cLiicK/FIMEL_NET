namespace Fimel.Models
{
    public class ExamenPaciente
    {
        public int Id { get; set; }
        public int IdPaciente { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string? NombreArchivo { get; set; }
        public string? ContenidoArchivo { get; set; }
        public string? MimeType { get; set; }

        /// <summary>Clave del archivo en el almacenamiento externo (Cloudflare R2). Si tiene valor, el archivo se entrega desde ahí y no desde ContenidoArchivo.</summary>
        [System.ComponentModel.DataAnnotations.MaxLength(300)]
        public string? RutaArchivo { get; set; }

        /// <summary>Tamaño del archivo guardado, en bytes.</summary>
        public long? TamanoBytes { get; set; }
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
