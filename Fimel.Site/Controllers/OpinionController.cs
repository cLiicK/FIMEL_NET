using Fimel.Models;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Site.Controllers
{
    /// <summary>
    /// Página pública (sin sesión) donde el paciente deja su opinión sobre la atención, desde el link del correo
    /// o el que le compartió el profesional. El GET solo muestra el formulario; la respuesta se guarda en el POST.
    /// </summary>
    [Fimel.Site.Filters.PermitirSinSesion]
    public class OpinionController : Controller
    {
        private readonly APIClient _api;

        public OpinionController(IConfiguration config) => _api = new APIClient(config["API_URL"]);

        public class OpinionVM
        {
            public string Token { get; set; } = string.Empty;
            public string NombreProfesional { get; set; } = string.Empty;
            public string? Institucion { get; set; }
            public string? LogoBase64 { get; set; }
            public string? NombrePaciente { get; set; }
            public string? Error { get; set; }
        }

        [HttpGet("Opinion/{token}")]
        public IActionResult Index(string token)
        {
            var (encuesta, error) = ObtenerEncuesta(token);
            if (encuesta == null) return View("Estado", error);
            return View(ArmarVM(encuesta));
        }

        [HttpPost("Opinion/{token}")]
        [ValidateAntiForgeryToken]
        public IActionResult Responder(string token, RespuestaEncuesta respuesta)
        {
            var (encuesta, error) = ObtenerEncuesta(token);
            if (encuesta == null) return View("Estado", error);

            if (respuesta.Calificacion < 1 || respuesta.Calificacion > 5)
            {
                var vm = ArmarVM(encuesta);
                vm.Error = "Selecciona una calificación de 1 a 5 estrellas.";
                return View("Index", vm);
            }

            if (respuesta.Anonimo) respuesta.Nombre = null;

            bool? ok = null;
            try { ok = _api.Post<bool?, RespuestaEncuesta>($"EncuestasAtencion/Responder/{Uri.EscapeDataString(token)}", respuesta); }
            catch (Exception ex) { Logger.Log($"Error Opinion Responder: {ex}"); }

            if (ok != true)
                return View("Estado", "No pudimos registrar tu opinión. Intenta nuevamente en unos minutos.");

            return View("Estado", "¡Gracias por tu opinión! Nos ayuda a mejorar la atención.");
        }

        private (EncuestaAtencion? encuesta, string error) ObtenerEncuesta(string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token) || token.Length > 64) return (null, "El link no es válido.");

                EncuestaAtencion? encuesta = _api.Get<EncuestaAtencion>($"EncuestasAtencion/Token/{Uri.EscapeDataString(token)}");
                if (encuesta == null) return (null, "El link no es válido.");
                if (encuesta.FechaRespuesta != null) return (null, "Esta encuesta ya fue respondida. ¡Gracias por tu opinión!");
                if (encuesta.FechaVencimiento < DateTime.Now) return (null, "El plazo para responder esta encuesta ya venció.");
                return (encuesta, string.Empty);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Opinion ObtenerEncuesta: {ex}");
                return (null, "No pudimos cargar la encuesta. Intenta nuevamente en unos minutos.");
            }
        }

        private static OpinionVM ArmarVM(EncuestaAtencion e) => new()
        {
            Token = e.Token,
            NombreProfesional = $"{e.Profesional?.Nombres} {e.Profesional?.ApellidoPaterno}".Trim(),
            Institucion = e.Institucion?.RazonSocial,
            LogoBase64 = e.Institucion?.Logo,
            NombrePaciente = e.NombrePaciente
        };
    }
}
