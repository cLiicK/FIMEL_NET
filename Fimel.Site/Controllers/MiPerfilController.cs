using Fimel.Models;
using Fimel.Models.Integraciones;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Site.Controllers
{
    /// <summary>
    /// "Mi perfil público": el profesional (gratuito o de cuenta completa) edita su página pública fimel.cl/p/{slug}.
    /// </summary>
    public class MiPerfilController : Controller
    {
        private readonly APIClient APIBase;
        private readonly IConfiguration config;

        public MiPerfilController(IConfiguration config)
        {
            this.config = config;
            APIBase = new APIClient(config["API_URL"]);
        }

        private Usuarios? UsuarioSesion() => new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado") ?? string.Empty);

        public IActionResult Index()
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return RedirectToAction("Login", "Login");

            PerfilPublico? perfil = APIBase.Get<PerfilPublico>($"PerfilesPublicos/Mio/{usuario.Id}");
            if (perfil == null) return RedirectToAction("Inicio", "Login");

            ViewBag.UrlBase = UrlBase();
            return View(perfil);
        }

        [HttpPost]
        public IActionResult Guardar([FromBody] PerfilPublico datos)
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return Json(new { success = false, message = "Tu sesión expiró. Vuelve a ingresar." });

            try
            {
                if (!string.IsNullOrEmpty(datos.Foto))
                {
                    int coma = datos.Foto.IndexOf(',');
                    if (datos.Foto.StartsWith("data:") && coma > 0) datos.Foto = datos.Foto[(coma + 1)..];
                }

                ResultadoApi? r = APIBase.Post<ResultadoApi?, PerfilPublico>($"PerfilesPublicos/Mio/{usuario.Id}/Guardar", datos);
                if (r == null) return Json(new { success = false, message = "No se pudo guardar el perfil." });
                if (!r.Ok) return Json(new { success = false, message = r.Mensaje });

                return Json(new { success = true, message = "Tu perfil quedó guardado.", url = $"{UrlBase()}p/{r.Dato}", slug = r.Dato });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error MiPerfil Guardar: {ex}");
                return Json(new { success = false, message = "No se pudo guardar el perfil." });
            }
        }

        /// <summary>El profesional gratuito pide la cuenta completa: se registra la fecha y se avisa a Fimel por correo.</summary>
        [HttpPost]
        public IActionResult SolicitarPlanCompleto()
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return Json(new { success = false, message = "Tu sesión expiró. Vuelve a ingresar." });

            try
            {
                ResultadoApi? r = APIBase.Post<ResultadoApi?, object>($"PerfilesPublicos/SolicitarPlanCompleto/{usuario.Id}", new { });
                if (r?.Ok != true) return Json(new { success = false, message = r?.Mensaje ?? "No se pudo enviar la solicitud." });

                PerfilPublico? perfil = APIBase.Get<PerfilPublico>($"PerfilesPublicos/Mio/{usuario.Id}");
                string nombre = $"{usuario.Nombres} {usuario.ApellidoPaterno}".Trim();
                string html = $@"<div style=""font-family:Arial,Helvetica,sans-serif; font-size:14px; color:#333"">
<p><strong>{System.Net.WebUtility.HtmlEncode(nombre)}</strong> pidió activar la cuenta completa de Fimel.</p>
<p>Profesión: {System.Net.WebUtility.HtmlEncode(perfil?.Profesion ?? "-")}<br>
Comuna: {System.Net.WebUtility.HtmlEncode(perfil?.Comuna ?? "-")}<br>
Correo: {System.Net.WebUtility.HtmlEncode(usuario.Email ?? "-")}<br>
Teléfono: {System.Net.WebUtility.HtmlEncode(perfil?.Telefono ?? "-")}<br>
Perfil: <a href=""{UrlBase()}p/{perfil?.Slug}"">{UrlBase()}p/{perfil?.Slug}</a></p>
<p>Se activa desde Administración → Profesionales gratuitos.</p></div>";

                new Utileria().EnviarCorreoEnSegundoPlano(new EnvioCorreo
                {
                    Destinatarios = new List<string> { config["Fimel:CorreoSolicitudes"] ?? "contacto@fimel.cl" },
                    Asunto = $"Solicitud de cuenta completa — {nombre}",
                    CuerpoCorreo = html,
                    ResponderA = usuario.Email
                }, new List<(string, string, string)>(), "Fimel");

                return Json(new { success = true, message = "¡Recibimos tu solicitud! Te contactaremos pronto para activar tu cuenta completa." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error MiPerfil SolicitarPlanCompleto: {ex}");
                return Json(new { success = false, message = "No se pudo enviar la solicitud." });
            }
        }

        private string UrlBase()
        {
            string url = config["URL_SITIO"] ?? $"{Request.Scheme}://{Request.Host}{Request.PathBase}/";
            return url.EndsWith('/') ? url : url + "/";
        }
    }
}
