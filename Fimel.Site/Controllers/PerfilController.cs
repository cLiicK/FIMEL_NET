using Fimel.Models;
using Fimel.Models.Integraciones;
using Fimel.Site.Services;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Site.Controllers
{
    /// <summary>Perfil público del profesional: fimel.cl/p/{slug}. Sin sesión.</summary>
    [Fimel.Site.Filters.PermitirSinSesion]
    public class PerfilController : Controller
    {
        private readonly APIClient _api;

        public PerfilController(IConfiguration config) => _api = new APIClient(config["API_URL"]);

        public class PerfilVM
        {
            public PerfilPublico Perfil { get; set; } = null!;
            public List<PrestacionPerfil> Prestaciones { get; set; } = new();
            public List<OpinionPublica> Opiniones { get; set; } = new();
            public List<string> Temas { get; set; } = new();
        }

        [HttpGet("p/{slug}")]
        public IActionResult Index(string slug)
        {
            try
            {
                PerfilPublico? perfil = _api.Get<PerfilPublico>($"PerfilesPublicos/Slug/{Uri.EscapeDataString(slug)}");
                if (perfil == null)
                {
                    Response.StatusCode = 404;
                    return View("NoEncontrado");
                }

                // Siempre la dirección canónica (sin mayúsculas ni tildes)
                if (perfil.Slug != slug) return RedirectPermanent($"~/p/{perfil.Slug}");

                var vm = new PerfilVM
                {
                    Perfil = perfil,
                    Opiniones = _api.Get<List<OpinionPublica>>($"PerfilesPublicos/Opiniones/{perfil.Slug}") ?? new(),
                    Temas = (perfil.Temas ?? string.Empty).Split(',').Select(t => t.Trim()).Where(t => t.Length > 0).ToList()
                };
                try { vm.Prestaciones = System.Text.Json.JsonSerializer.Deserialize<List<PrestacionPerfil>>(perfil.Prestaciones ?? "[]") ?? new(); }
                catch { vm.Prestaciones = new(); }

                return View(vm);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Perfil Index {slug}: {ex}");
                Response.StatusCode = 404;
                return View("NoEncontrado");
            }
        }

        [HttpGet("p/{slug}/foto")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Foto(string slug)
        {
            try
            {
                ResultadoApi? r = _api.Get<ResultadoApi>($"PerfilesPublicos/Foto/{Uri.EscapeDataString(slug)}");
                if (r?.Ok != true || string.IsNullOrEmpty(r.Dato)) return NotFound();

                string base64 = r.Dato;
                int coma = base64.IndexOf(',');
                if (base64.StartsWith("data:") && coma > 0) base64 = base64[(coma + 1)..];
                return File(Convert.FromBase64String(base64), "image/jpeg");
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Perfil Foto {slug}: {ex}");
                return NotFound();
            }
        }

        /// <summary>"Añadir tu opinión": manda al correo del visitante el link de la encuesta (así cada opinión queda ligada a un correo real).</summary>
        [HttpPost("p/{slug}/opinar")]
        [ValidateAntiForgeryToken]
        public IActionResult Opinar(string slug, string nombre, string email, string? sitioWeb)
        {
            // Trampa para robots: el campo sitioWeb está oculto y una persona no lo llena
            if (!string.IsNullOrEmpty(sitioWeb)) return Json(new { success = true, message = "Revisa tu correo para continuar." });

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(email))
                return Json(new { success = false, message = "Ingresa tu nombre y tu correo." });

            try
            {
                EncuestaAtencion? encuesta = _api.Post<EncuestaAtencion?, SolicitudOpinionPublica>(
                    $"PerfilesPublicos/OpinionPublica/{Uri.EscapeDataString(slug)}",
                    new SolicitudOpinionPublica { Nombre = nombre.Trim(), Email = email.Trim() });

                if (encuesta == null)
                    return Json(new { success = false, message = "Revisa que el correo esté bien escrito." });
                if (encuesta.Comentario == "YA_RESPONDIO")
                    return Json(new { success = false, message = "Ya dejaste una opinión sobre este profesional en los últimos 30 días." });

                Task.Run(() =>
                {
                    try { EncuestaAtencionBackgroundService.EnviarEncuesta(encuesta); }
                    catch (Exception ex) { Logger.Log($"Error al enviar encuesta pública {encuesta.Id}: {ex}"); }
                });

                return Json(new { success = true, message = $"Te enviamos un correo a {email.Trim()} con el link para dejar tu opinión. Revisa también la carpeta de spam." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Perfil Opinar {slug}: {ex}");
                return Json(new { success = false, message = "No pudimos procesar tu solicitud. Intenta nuevamente en unos minutos." });
            }
        }
    }
}
