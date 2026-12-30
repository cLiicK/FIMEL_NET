using Microsoft.Extensions.Configuration;

namespace Fimel.Utils.Almacenamiento
{
    /// <summary>
    /// Almacenamiento de archivos de pacientes (exámenes, etc.) fuera de la BD. La BD guarda solo la clave (ruta) y
    /// metadatos; el archivo se entrega con una URL firmada de corta duración, después de validar permisos.
    /// Hoy Cloudflare R2 (AlmacenamientoR2); para otro proveedor S3 basta implementar esta interfaz y sumarlo a Crear().
    /// </summary>
    public interface IAlmacenamientoArchivos
    {
        /// <summary>True si los archivos nuevos se guardan en el proveedor externo; false = siguen en Base64 en la BD.</summary>
        bool Disponible { get; }

        Task SubirAsync(string clave, byte[] contenido, string mimeType, CancellationToken ct = default);

        /// <summary>URL temporal (AlmacenamientoArchivos:MinutosUrlFirmada) que descarga o muestra el archivo con su nombre original.</summary>
        string UrlFirmada(string clave, string nombreArchivo, string mimeType, bool descargar = false);

        /// <summary>Tamaño del objeto, o null si no existe.</summary>
        Task<long?> TamanoAsync(string clave, CancellationToken ct = default);

        /// <summary>No falla si el objeto ya no existe.</summary>
        Task EliminarAsync(string clave, CancellationToken ct = default);
    }

    /// <summary>Proveedor "BaseDatos": los archivos siguen en Base64 en la BD (comportamiento anterior a R2).</summary>
    public class SinAlmacenamientoExterno : IAlmacenamientoArchivos
    {
        public bool Disponible => false;
        public Task SubirAsync(string clave, byte[] contenido, string mimeType, CancellationToken ct = default) =>
            throw new InvalidOperationException("No hay almacenamiento externo configurado (AlmacenamientoArchivos:Proveedor).");
        public string UrlFirmada(string clave, string nombreArchivo, string mimeType, bool descargar = false) =>
            throw new InvalidOperationException("No hay almacenamiento externo configurado (AlmacenamientoArchivos:Proveedor).");
        public Task<long?> TamanoAsync(string clave, CancellationToken ct = default) => Task.FromResult<long?>(null);
        public Task EliminarAsync(string clave, CancellationToken ct = default) => Task.CompletedTask;
    }

    public static class AlmacenamientoArchivos
    {
        /// <summary>Crea el proveedor según AlmacenamientoArchivos:Proveedor. Si R2 está incompleto, lo registra en el log y usa la BD.</summary>
        public static IAlmacenamientoArchivos Crear(IConfiguration config)
        {
            var opciones = config.GetSection(AlmacenamientoArchivosOptions.Seccion).Get<AlmacenamientoArchivosOptions>() ?? new();
            switch ((opciones.Proveedor ?? "").Trim().ToLowerInvariant())
            {
                case "r2":
                    var r2 = opciones.R2;
                    if (string.IsNullOrWhiteSpace(r2.Endpoint) || string.IsNullOrWhiteSpace(r2.AccessKeyId)
                        || string.IsNullOrWhiteSpace(r2.SecretAccessKey) || string.IsNullOrWhiteSpace(r2.Bucket))
                    {
                        Logger.Log("AlmacenamientoArchivos: Proveedor R2 sin Endpoint/AccessKeyId/SecretAccessKey/Bucket completos; los archivos se guardan en la BD.");
                        return new SinAlmacenamientoExterno();
                    }
                    return new AlmacenamientoR2(opciones);
                default:
                    return new SinAlmacenamientoExterno();
            }
        }

        /// <summary>Clave de un examen en el bucket: examenes/{idPaciente}/{año}/{guid}{ext}. No incluye nombre ni datos del paciente.</summary>
        public static string ClaveExamen(int idPaciente, string? nombreArchivo)
        {
            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();
            if (ext.Length > 10 || ext.Any(c => !char.IsLetterOrDigit(c) && c != '.')) ext = "";
            return $"examenes/{idPaciente}/{DateTime.Now:yyyy}/{Guid.NewGuid():N}{ext}";
        }
    }
}
