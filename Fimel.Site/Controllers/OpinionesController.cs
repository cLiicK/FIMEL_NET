using Fimel.Models;
using Fimel.Models.Extensions;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;
using static Fimel.Models.Enums;

namespace Fimel.Site.Controllers
{
    /// <summary>
    /// Opiniones de los pacientes. Cada profesional ve las suyas; el Administrador ve las de todos los profesionales
    /// de su institución. También genera el link de la encuesta para compartir con el paciente.
    /// </summary>
    public class OpinionesController : Controller
    {
        private readonly APIClient APIBase;
        private readonly IConfiguration config;

        public OpinionesController(IConfiguration config)
        {
            this.config = config;
            APIBase = new APIClient(config["API_URL"]);
        }

        private Usuarios? UsuarioSesion() => new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));

        public IActionResult Index()
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return RedirectToAction("Login", "Login");

            ViewBag.EsAdministrador = usuario.TieneAlgunPerfil(EnumPerfiles.Administrador, EnumPerfiles.SuperAdmin);
            ViewBag.IdUsuario = usuario.Id;
            ViewBag.EsGratuito = Filters.PlanGratuitoFilter.SoloPlanGratuito(usuario);
            return View();
        }

        [HttpGet]
        public IActionResult ObtenerResumen(int profesionalId = -1)
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return Json(new { success = false, message = "Tu sesión expiró. Vuelve a ingresar." });

            try
            {
                // -1 = las propias (vista inicial); 0 = toda la institución (solo administrador)
                int id = profesionalId == -1 ? usuario.Id : profesionalId;
                ResumenOpiniones? resumen = APIBase.Get<ResumenOpiniones>($"EncuestasAtencion/Resumen?usuarioId={usuario.Id}&profesionalId={id}");
                if (resumen == null) return Json(new { success = false, message = "No se pudieron cargar las opiniones." });

                return Json(new { success = true, data = resumen });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Opiniones ObtenerResumen: {ex}");
                return Json(new { success = false, message = "No se pudieron cargar las opiniones." });
            }
        }

        [HttpPost]
        public IActionResult CambiarEncuestaAutomatica(bool activa)
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return Json(new { success = false, message = "Tu sesión expiró. Vuelve a ingresar." });

            try
            {
                var configUsuario = APIBase.Get<ConfiguracionUsuario>($"ConfiguracionesUsuario/GetByUser/{usuario.Id}");
                if (configUsuario == null)
                    return Json(new { success = false, message = "Primero guarda tu configuración en \"Mi configuración\"." });

                bool? ok = APIBase.Put<bool?>($"EncuestasAtencion/EncuestaAutomatica/{usuario.Id}?activa={activa.ToString().ToLower()}", null);
                if (ok != true) return Json(new { success = false, message = "No se pudo guardar el cambio." });

                return Json(new
                {
                    success = true,
                    message = activa
                        ? "Listo. Desde hoy, tus pacientes atendidos recibirán la encuesta por correo a las 19:00."
                        : "Listo. Ya no se enviará la encuesta por correo."
                });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Opiniones CambiarEncuestaAutomatica: {ex}");
                return Json(new { success = false, message = "No se pudo guardar el cambio." });
            }
        }

        /// <summary>
        /// Genera (o reutiliza) el link de la encuesta para compartir con el paciente por WhatsApp o copiándolo.
        /// Sin paciente ni consulta, el link es genérico y el paciente escribe su nombre (o responde anónimo).
        /// </summary>
        [HttpPost]
        public IActionResult GenerarLink(int? idPaciente, int? idConsulta)
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return Json(new { success = false, message = "Tu sesión expiró. Vuelve a ingresar." });

            try
            {
                string query = $"usuarioId={usuario.Id}";
                if (idPaciente.HasValue) query += $"&idPaciente={idPaciente}";
                if (idConsulta.HasValue) query += $"&idConsulta={idConsulta}";

                EncuestaAtencion? encuesta = APIBase.Post<EncuestaAtencion?, object>($"EncuestasAtencion/GenerarLink?{query}", new { });
                if (encuesta == null || string.IsNullOrEmpty(encuesta.Token))
                    return Json(new { success = false, message = "No se pudo generar el link." });

                string? telefono = null;
                if (encuesta.IdPaciente.HasValue)
                {
                    var paciente = APIBase.Get<Pacientes>($"Pacientes/{encuesta.IdPaciente}?usuarioId={usuario.Id}");
                    if (paciente?.Celular != null) telefono = paciente.Celular.ToString();
                }

                string url = UrlEncuesta(config, encuesta.Token, $"{Request.Scheme}://{Request.Host}{Request.PathBase}/");
                string profesional = $"{usuario.Nombres} {usuario.ApellidoPaterno}".Trim();
                string saludo = string.IsNullOrWhiteSpace(encuesta.NombrePaciente) ? "Hola" : $"Hola {encuesta.NombrePaciente.Split(' ')[0]}";
                string mensaje = $"{saludo}, gracias por atenderte con {profesional}. ¿Nos cuentas cómo fue tu atención? Toma menos de un minuto: {url}";

                return Json(new
                {
                    success = true,
                    url,
                    mensaje,
                    telefono,
                    nombre = encuesta.NombrePaciente,
                    token = encuesta.Token,
                    correo = encuesta.CorreoPaciente
                });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Opiniones GenerarLink: {ex}");
                return Json(new { success = false, message = "No se pudo generar el link." });
            }
        }

        /// <summary>Envía al correo del paciente el link de una encuesta ya generada (botón "Enviar por correo").</summary>
        [HttpPost]
        public IActionResult EnviarCorreo(string token)
        {
            Usuarios? usuario = UsuarioSesion();
            if (usuario == null) return Json(new { success = false, message = "Tu sesión expiró. Vuelve a ingresar." });

            try
            {
                EncuestaAtencion? encuesta = string.IsNullOrWhiteSpace(token) ? null
                    : APIBase.Get<EncuestaAtencion>($"EncuestasAtencion/Token/{Uri.EscapeDataString(token)}");
                if (encuesta == null || encuesta.IdProfesional != usuario.Id)
                    return Json(new { success = false, message = "No se encontró la encuesta." });
                if (encuesta.FechaRespuesta != null)
                    return Json(new { success = false, message = "El paciente ya respondió esta encuesta." });
                if (string.IsNullOrWhiteSpace(encuesta.CorreoPaciente))
                    return Json(new { success = false, message = "El paciente no tiene un correo registrado." });

                // EnviarCorreo no lanza excepción: si falla queda en el log y en BitacoraMensajerias
                Task.Run(() =>
                {
                    try { Services.EncuestaAtencionBackgroundService.EnviarEncuesta(encuesta); }
                    catch (Exception ex) { Logger.Log($"Error al enviar encuesta {encuesta.Id} por correo: {ex}"); }
                });

                return Json(new { success = true, message = $"Se envió la encuesta a {encuesta.CorreoPaciente}." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Opiniones EnviarCorreo: {ex}");
                return Json(new { success = false, message = "No se pudo enviar el correo." });
            }
        }

        public static string UrlEncuesta(IConfiguration config, string token, string urlRespaldo)
        {
            string urlSitio = config["URL_SITIO"] ?? urlRespaldo;
            if (!urlSitio.EndsWith('/')) urlSitio += "/";
            return $"{urlSitio}Opinion/{token}";
        }
    }
}
