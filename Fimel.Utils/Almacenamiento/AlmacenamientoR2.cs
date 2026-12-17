using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Fimel.Utils.Almacenamiento
{
    /// <summary>
    /// Cloudflare R2 vía API S3 (AWSSDK.S3). Bucket privado: nada es público, todo se entrega con URL firmada.
    /// R2 no soporta el streaming SigV4 ni los checksums por defecto del SDK, por eso DisablePayloadSigning y
    /// DisableDefaultChecksumValidation (https://developers.cloudflare.com/r2/examples/aws/aws-sdk-net/).
    /// </summary>
    public class AlmacenamientoR2 : IAlmacenamientoArchivos, IDisposable
    {
        private readonly AmazonS3Client cliente;
        private readonly string bucket;
        private readonly int minutosUrl;

        public AlmacenamientoR2(AlmacenamientoArchivosOptions opciones)
        {
            var r2 = opciones.R2;
            bucket = r2.Bucket!;
            minutosUrl = opciones.MinutosUrlFirmada > 0 ? opciones.MinutosUrlFirmada : 5;
            cliente = new AmazonS3Client(
                new BasicAWSCredentials(r2.AccessKeyId, r2.SecretAccessKey),
                new AmazonS3Config
                {
                    ServiceURL = r2.Endpoint!.TrimEnd('/'),
                    ForcePathStyle = true,
                    AuthenticationRegion = "auto",
                    RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                    ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
                });
        }

        public bool Disponible => true;

        public async Task SubirAsync(string clave, byte[] contenido, string mimeType, CancellationToken ct = default)
        {
            using var ms = new MemoryStream(contenido, writable: false);
            await cliente.PutObjectAsync(new PutObjectRequest
            {
                BucketName = bucket,
                Key = clave,
                InputStream = ms,
                ContentType = string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType,
                DisablePayloadSigning = true,
                DisableDefaultChecksumValidation = true
            }, ct);
        }

        public string UrlFirmada(string clave, string nombreArchivo, string mimeType, bool descargar = false)
        {
            var solicitud = new GetPreSignedUrlRequest
            {
                BucketName = bucket,
                Key = clave,
                Verb = HttpVerb.GET,
                Protocol = Protocol.HTTPS,
                Expires = DateTime.UtcNow.AddMinutes(minutosUrl)
            };
            solicitud.ResponseHeaderOverrides.ContentType = string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType;
            solicitud.ResponseHeaderOverrides.ContentDisposition = ContentDisposition(nombreArchivo, descargar);
            return cliente.GetPreSignedURL(solicitud);
        }

        public async Task<long?> TamanoAsync(string clave, CancellationToken ct = default)
        {
            try
            {
                var meta = await cliente.GetObjectMetadataAsync(new GetObjectMetadataRequest { BucketName = bucket, Key = clave }, ct);
                return meta.ContentLength;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public async Task EliminarAsync(string clave, CancellationToken ct = default)
        {
            await cliente.DeleteObjectAsync(new DeleteObjectRequest { BucketName = bucket, Key = clave }, ct);
        }

        /// <summary>inline/attachment con el nombre original (RFC 6266: filename ASCII + filename* UTF-8).</summary>
        private static string ContentDisposition(string? nombre, bool descargar)
        {
            nombre = string.IsNullOrWhiteSpace(nombre) ? "archivo" : Path.GetFileName(nombre);
            string ascii = new string(nombre.Select(c => c < 128 && c != '"' && c != '\\' && !char.IsControl(c) ? c : '_').ToArray());
            return $"{(descargar ? "attachment" : "inline")}; filename=\"{ascii}\"; filename*=UTF-8''{Uri.EscapeDataString(nombre)}";
        }

        public void Dispose() => cliente.Dispose();
    }
}
