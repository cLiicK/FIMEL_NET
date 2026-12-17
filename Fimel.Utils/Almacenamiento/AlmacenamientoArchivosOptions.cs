namespace Fimel.Utils.Almacenamiento
{
    /// <summary>
    /// Sección "AlmacenamientoArchivos" de la configuración. Las llaves de R2 van en appsettings.Secrets.json (no versionado).
    /// </summary>
    public class AlmacenamientoArchivosOptions
    {
        public const string Seccion = "AlmacenamientoArchivos";

        /// <summary>
        /// "BaseDatos" (por defecto: los archivos nuevos siguen guardándose en Base64 en la BD) o "R2" (Cloudflare R2).
        /// </summary>
        public string Proveedor { get; set; } = "BaseDatos";

        /// <summary>Duración de las URLs firmadas con que el Site entrega cada archivo.</summary>
        public int MinutosUrlFirmada { get; set; } = 5;

        public R2Options R2 { get; set; } = new();

        public class R2Options
        {
            /// <summary>https://&lt;account_id&gt;.r2.cloudflarestorage.com</summary>
            public string? Endpoint { get; set; }
            /// <summary>Cloudflare → R2 → Manage R2 API Tokens (permiso Object Read &amp; Write sobre el bucket).</summary>
            public string? AccessKeyId { get; set; }
            public string? SecretAccessKey { get; set; }
            /// <summary>Bucket privado del entorno (uno para testing y otro para producción).</summary>
            public string? Bucket { get; set; }
        }
    }
}
