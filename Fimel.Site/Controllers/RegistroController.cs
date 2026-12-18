using Fimel.Models;
using Fimel.Models.Integraciones;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Site.Controllers
{
    /// <summary>
    /// Registro gratuito de profesionales (sin sesión). Crea la cuenta pendiente y envía un correo de confirmación;
    /// al confirmar, la cuenta se activa y su perfil público queda visible.
    /// </summary>
    [Fimel.Site.Filters.PermitirSinSesion]
    public class RegistroController : Controller
    {
        private readonly APIClient _api;
        private readonly IConfiguration _config;

        public RegistroController(IConfiguration config)
        {
            _config = config;
            _api = new APIClient(config["API_URL"]);
        }

        [HttpGet("registro")]
        public IActionResult Index() => View(new RegistroProfesional());

        [HttpPost("registro")]
        [ValidateAntiForgeryToken]
        public IActionResult Index(RegistroProfesional datos, string? rutCompleto, string password2, bool aceptaTerminos, string? sitioWeb)
        {
            if (!string.IsNullOrEmpty(sitioWeb)) return View("Listo", datos.Email);

            if (!string.IsNullOrWhiteSpace(rutCompleto))
            {
                var (rut, dv) = SepararRut(rutCompleto);
                if (rut == null) return ConError(datos, "El RUT no es válido.");
                datos.Rut = rut;
                datos.Dv = dv;
            }
            if (datos.Password != password2) return ConError(datos, "Las contraseñas no coinciden.");
            if (!aceptaTerminos) return ConError(datos, "Debes aceptar que tu perfil y las opiniones de tus pacientes se publiquen en Fimel.");

            try
            {
                ResultadoApi? r = _api.Post<ResultadoApi?, RegistroProfesional>("PerfilesPublicos/Registrar", datos);
                if (r == null) return ConError(datos, "No pudimos crear tu cuenta. Intenta nuevamente en unos minutos.");
                if (!r.Ok) return ConError(datos, r.Mensaje ?? "No pudimos crear tu cuenta.");

                EnviarCorreoConfirmacion(datos.Email.Trim().ToLowerInvariant(), datos.Nombres.Trim(), r.Dato!);
                return View("Listo", datos.Email.Trim());
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Registro: {ex}");
                return ConError(datos, "No pudimos crear tu cuenta. Intenta nuevamente en unos minutos.");
            }
        }

        [HttpGet("registro/confirmar/{token}")]
        public IActionResult Confirmar(string token)
        {
            try
            {
                ResultadoApi? r = _api.Post<ResultadoApi?, object>($"PerfilesPublicos/Confirmar/{Uri.EscapeDataString(token)}", new { });
                ViewBag.Ok = r?.Ok == true;
                ViewBag.Mensaje = r?.Ok == true
                    ? $"¡Listo! Tu cuenta quedó activa. Ingresa con tu correo ({r.Dato}) y la contraseña que elegiste para completar tu perfil."
                    : r?.Mensaje ?? "No pudimos confirmar tu cuenta.";
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Registro Confirmar: {ex}");
                ViewBag.Ok = false;
                ViewBag.Mensaje = "No pudimos confirmar tu cuenta. Intenta nuevamente en unos minutos.";
            }
            return View();
        }

        private IActionResult ConError(RegistroProfesional datos, string mensaje)
        {
            ViewBag.Error = mensaje;
            datos.Password = string.Empty;
            return View("Index", datos);
        }

        private void EnviarCorreoConfirmacion(string email, string nombre, string token)
        {
            string urlSitio = _config["URL_SITIO"] ?? $"{Request.Scheme}://{Request.Host}{Request.PathBase}/";
            if (!urlSitio.EndsWith('/')) urlSitio += "/";
            string url = $"{urlSitio}registro/confirmar/{token}";
            string n = System.Net.WebUtility.HtmlEncode(nombre);

            string html = $@"<div style=""font-family:Arial,Helvetica,sans-serif; color:#333; font-size:15px; line-height:1.6; max-width:560px"">
<h2 style=""color:#0d86b3"">Confirma tu cuenta en Fimel</h2>
<p>Hola {n}, gracias por crear tu perfil profesional en Fimel.</p>
<p>Para activar tu cuenta y publicar tu perfil, confirma tu correo:</p>
<p><a href=""{url}"" style=""background:#0d86b3; color:#fff; text-decoration:none; padding:12px 22px; border-radius:8px; font-weight:700; display:inline-block"">Confirmar mi correo</a></p>
<p style=""font-size:12px; color:#7a8794"">Si el botón no funciona, copia este enlace: <a href=""{url}"" style=""color:#0d86b3; word-break:break-all"">{url}</a><br>
Si no creaste esta cuenta, ignora este correo.</p></div>";

            new Utileria().EnviarCorreoEnSegundoPlano(new EnvioCorreo
            {
                Destinatarios = new List<string> { email },
                Asunto = "Confirma tu cuenta en Fimel",
                CuerpoCorreo = html
            }, new List<(string, string, string)>(), "Fimel");
        }

        /// <summary>"12.345.678-5" → (12345678, "5"), validando el dígito verificador.</summary>
        private static (int? rut, string? dv) SepararRut(string texto)
        {
            string limpio = new string(texto.ToUpperInvariant().Where(c => char.IsDigit(c) || c == 'K').ToArray());
            if (limpio.Length < 2) return (null, null);
            string cuerpo = limpio[..^1];
            string dv = limpio[^1..];
            if (!int.TryParse(cuerpo, out int rut) || rut < 1_000_000) return (null, null);

            int suma = 0, multiplo = 2;
            for (int i = cuerpo.Length - 1; i >= 0; i--)
            {
                suma += (cuerpo[i] - '0') * multiplo;
                multiplo = multiplo == 7 ? 2 : multiplo + 1;
            }
            int resto = 11 - (suma % 11);
            string esperado = resto == 11 ? "0" : resto == 10 ? "K" : resto.ToString();
            return esperado == dv ? (rut, dv) : (null, null);
        }
    }
}
