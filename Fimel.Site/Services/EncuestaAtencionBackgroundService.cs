using Fimel.Models;
using Fimel.Models.Integraciones;
using Fimel.Utils;

namespace Fimel.Site.Services
{
    /// <summary>
    /// Todos los días (por defecto a las 19:00) envía la encuesta de opinión a los pacientes atendidos ese día por
    /// profesionales que activaron el envío automático (ConfiguracionUsuario.EncuestaAutomatica, desactivado por defecto).
    /// Para no repetir el bloqueo por envío masivo de la casilla de correo: tope diario de correos, pausa entre cada uno
    /// y como máximo una encuesta por paciente y profesional cada 30 días (esto lo filtra la API).
    /// Configurable con EncuestaAtencion:HoraEnvio, EncuestaAtencion:MaxCorreosDiarios y EncuestaAtencion:SegundosEntreCorreos.
    /// </summary>
    public class EncuestaAtencionBackgroundService : BackgroundService
    {
        private readonly ILogger<EncuestaAtencionBackgroundService> _logger;
        private static readonly IConfiguration _config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .Build();
        private static readonly APIClient _apiClient = new APIClient(_config["API_URL"]);

        private static int HoraEnvio => _config.GetValue("EncuestaAtencion:HoraEnvio", 19);
        private static int MaxCorreosDiarios => _config.GetValue("EncuestaAtencion:MaxCorreosDiarios", 40);
        private static int SegundosEntreCorreos => _config.GetValue("EncuestaAtencion:SegundosEntreCorreos", 20);

        public EncuestaAtencionBackgroundService(ILogger<EncuestaAtencionBackgroundService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var ahora = DateTime.Now;
                var proximaEjecucion = ahora.Date.AddHours(HoraEnvio);
                if (ahora >= proximaEjecucion)
                    proximaEjecucion = proximaEjecucion.AddDays(1);

                var demora = proximaEjecucion - ahora;
                _logger.LogInformation("Servicio de encuestas de atención esperará {Minutos} minutos hasta la próxima ejecución.", (int)demora.TotalMinutes);

                await Task.Delay(demora, stoppingToken);

                if (!stoppingToken.IsCancellationRequested)
                    await EnviarEncuestasAsync(stoppingToken);
            }
        }

        private async Task EnviarEncuestasAsync(CancellationToken stoppingToken)
        {
            try
            {
                List<EncuestaAtencion>? encuestas = _apiClient.Post<List<EncuestaAtencion>, object>(
                    $"EncuestasAtencion/GenerarAutomaticas?max={MaxCorreosDiarios}", new { });

                if (encuestas == null || encuestas.Count == 0)
                {
                    _logger.LogInformation("No hay encuestas de atención para enviar hoy.");
                    return;
                }

                int enviadas = 0;
                foreach (var encuesta in encuestas)
                {
                    if (stoppingToken.IsCancellationRequested) break;
                    try
                    {
                        EnviarEncuesta(encuesta);
                        enviadas++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error al enviar encuesta de atención Id={Id}.", encuesta.Id);
                    }

                    await Task.Delay(TimeSpan.FromSeconds(SegundosEntreCorreos), stoppingToken);
                }

                _logger.LogInformation("Encuestas de atención enviadas: {Enviadas} de {Total}.", enviadas, encuestas.Count);
            }
            catch (TaskCanceledException) { }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el servicio de encuestas de atención.");
            }
        }

        public static void EnviarEncuesta(EncuestaAtencion encuesta)
        {
            if (string.IsNullOrWhiteSpace(encuesta.CorreoPaciente)) return;

            string? urlSitio = _config["URL_SITIO"];
            if (string.IsNullOrWhiteSpace(urlSitio))
            {
                Logger.Log("Encuesta de atención no enviada: falta URL_SITIO.");
                return;
            }
            if (!urlSitio.EndsWith('/')) urlSitio += "/";
            string url = $"{urlSitio}Opinion/{encuesta.Token}";

            string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "mails", "correo-encuesta-atencion.html");
            string logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "logo_fimel_correo.png");

            var profesional = encuesta.Profesional;
            string nombreProfesional = profesional != null ? $"{profesional.Nombres} {profesional.ApellidoPaterno}".Trim() : "tu profesional";
            string institucion = encuesta.Institucion?.RazonSocial ?? "FIMEL";
            string nombrePaciente = (encuesta.NombrePaciente ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;

            string cuerpo = File.ReadAllText(templatePath)
                .Replace("{{nombre_paciente}}", System.Net.WebUtility.HtmlEncode(nombrePaciente))
                .Replace("{{texto_intro}}", encuesta.Origen == EncuestaAtencion.OrigenPublica
                    ? $"Recibimos tu solicitud para opinar sobre <strong>{System.Net.WebUtility.HtmlEncode(nombreProfesional)}</strong>. Usa el botón para calificar la atención con estrellas y dejar un comentario. Puedes responder de forma anónima."
                    : $"Gracias por atenderte con <strong>{System.Net.WebUtility.HtmlEncode(nombreProfesional)}</strong>. Nos encantaría saber cómo fue tu experiencia: solo son unas estrellas y un comentario. Puedes responder de forma anónima.")
                .Replace("{{nombre_profesional}}", System.Net.WebUtility.HtmlEncode(nombreProfesional))
                .Replace("{{nombre_institucion}}", System.Net.WebUtility.HtmlEncode(institucion))
                .Replace("{{url_encuesta}}", url);

            string logoEfectivo = logoPath;
            string? logoTempPath = null;
            string? logoBase64 = encuesta.Institucion?.Logo;
            if (!string.IsNullOrEmpty(logoBase64))
            {
                logoTempPath = Path.Combine(Path.GetTempPath(), $"logo_inst_encuesta_{encuesta.Institucion!.Id}.png");
                File.WriteAllBytes(logoTempPath, Convert.FromBase64String(logoBase64));
                logoEfectivo = logoTempPath;
            }

            var correo = new EnvioCorreo
            {
                Destinatarios = new List<string> { encuesta.CorreoPaciente },
                Asunto = encuesta.Origen == EncuestaAtencion.OrigenPublica ? $"Tu opinión sobre {nombreProfesional}" : $"¿Cómo fue tu atención con {nombreProfesional}?",
                CuerpoCorreo = cuerpo,
                ResponderA = !string.IsNullOrWhiteSpace(profesional?.Email) ? profesional!.Email : encuesta.Institucion?.Email
            };

            string remitente = profesional != null ? $"{nombreProfesional} vía FIMEL" : institucion;
            new Utileria().EnviarCorreo(correo, new List<(string, string, string)> { (logoEfectivo, "logoImage", "image/png") }, remitente);

            if (logoTempPath != null && File.Exists(logoTempPath))
                File.Delete(logoTempPath);
        }
    }
}
