using System.Text.Json;
using Fimel.Models;
using Fimel.Models.Integraciones;
using Fimel.Site.ViewModels;
using Fimel.Utils;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Fimel.Site.Controllers
{
    public class LoginController : Controller
    {
        private readonly IConfiguration config;
        private readonly APIClient APIBase;
        public LoginController(IConfiguration config) { this.config = config; APIBase = new APIClient(config["API_URL"]); }

        [Fimel.Site.Filters.PermitirSinSesion]
        public IActionResult Index()
        {
            return RedirectToAction("Login", "Login");
        }

        [Fimel.Site.Filters.PermitirSinSesion]
        public IActionResult CerrarSesion()
        {
            HttpContext.Session.Remove("UsuarioConectado");
            HttpContext.Session.Remove("InstitucionSesion");
            return RedirectToAction("Login", "Login");
        }

        [Fimel.Site.Filters.PermitirSinSesion]
        public ActionResult Login(string? returnUrl = null, bool sesionExpirada = false)
        {
            bool urlLocal = !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl);

            // Con sesión activa no se muestra el login ni se borra la sesión: antes, abrir "Iniciar sesión"
            // (landing, perfil público) en otra pestaña cerraba la sesión de todas. Para salir está CerrarSesion.
            if (new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado")) != null)
                return urlLocal ? LocalRedirect(returnUrl!) : RedirectToAction("Inicio", "Login");

            // Solo URLs del propio sitio (evita redirecciones abiertas a otros dominios)
            if (urlLocal)
                ViewBag.ReturnUrl = returnUrl;
            if (sesionExpirada)
                ViewBag.MensajeError = Fimel.Site.Filters.SesionRequeridaFilter.MensajeSesionCaducada;
            return View(new Usuarios());
        }

        [HttpPost]
        [Fimel.Site.Filters.PermitirSinSesion]
        public ActionResult Login(string usuario, string password, string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                ViewBag.ReturnUrl = returnUrl;
            else
                returnUrl = null;

            Usuarios usuarioBD = APIBase.Get<Usuarios>($"Usuarios/GetByNombreUsuario/{usuario}");

            if (usuarioBD != null)
            {
                if (usuarioBD.Password == password)
                {
                    if (usuarioBD.RequiereCambioClave == "S")
                    {
                        string idEncriptado = Utileria.Encrypt(usuarioBD.Id.ToString());
                        return RedirectToAction("CambiarContrasenia", "Login", new { p = idEncriptado });
                    }
                    else
                    {
                        Instituciones institucion = APIBase.Get<Instituciones>($"Instituciones/{usuarioBD.IdInstitucion}");

                        HttpContext.Session.SetString("InstitucionSesion", JsonSerializer.Serialize(institucion));
                        HttpContext.Session.SetString("UsuarioConectado", JsonSerializer.Serialize(usuarioBD));
                        if (returnUrl != null)
                            return LocalRedirect(returnUrl);
                        return RedirectToAction("Inicio", "Login");
                    }
                }
                else
                    ViewBag.MensajeError = "Contraseña incorrecta";
            }
            else
                ViewBag.MensajeError = "Usuario no existe";

            return View();
        }

        public ActionResult Inicio()
        {
            return View();
        }

        [Fimel.Site.Filters.PermitirSinSesion]
        public ActionResult RecuperarContrasenia()
        {
            HttpContext.Session.Remove("UsuarioConectado");
            return View(new Usuarios());
        }

        [HttpPost]
        [Fimel.Site.Filters.PermitirSinSesion]
        public ActionResult RecuperarContrasenia(string email)
        {
            try
            {
                Usuarios usuario = APIBase.Get<Usuarios>($"Usuarios/GetByNombreUsuario/{email}");
                string asunto = string.Empty;
                string cuerpoCorreo = string.Empty;
                string enlaceEncriptado = string.Empty;

                if (usuario != null)
                {
                    string idEncriptado = Utileria.Encrypt(usuario.Id.ToString());
                    enlaceEncriptado = string.Format("{0}Login/CambiarContrasenia?p={1}", config["URL_SITIO"], idEncriptado);
                    asunto = "Solicitaste recuperar tu contraseña";

                    CorreoVM vm = new CorreoVM()
                    {
                        IdEncriptado = enlaceEncriptado,
                        Usuario = usuario
                    };

                    string body = ConvertViewToString("Plantillas/_Plantilla_RecuperarContrasenia", vm);

                    List<string> destinatarios = new List<string>();
                    destinatarios.Add(email);

                    EnvioCorreo correo = new EnvioCorreo()
                    {
                        Asunto = asunto,
                        CuerpoCorreo = body,
                        Destinatarios = destinatarios
                    };

                    new Utileria().EnviarCorreo(correo);
                    ViewBag.MensajeExito = "Recibirás un correo con instrucciones para reiniciar tu contraseña";
                }
                else
                    ViewBag.MensajeError = "No tenemos un usuario registrado con este email. Favor contáctese con el administrador.";

            }
            catch (Exception ex)
            {
                Logger.Log($"Error al RecuperarContrasena: {ex}");
                ViewBag.MensajeError = "Ha ocurrido un problema. Favor contáctese con el administrador.";
            }
            return View("RecuperarContrasenia", null);
        }

        [IgnoreAntiforgeryToken]
        [Fimel.Site.Filters.PermitirSinSesion]
        public IActionResult CambiarContrasenia()
        {
            try
            {
                string idUsuarioEncriptado = HttpContext.Request.Query["p"];

                if (!string.IsNullOrEmpty(idUsuarioEncriptado))
                    ViewBag.UsuarioEncryptado = idUsuarioEncriptado;
                else
                    ViewBag.MensajeError = "Ha ocurrido un problema. Favor contáctese con el administrador.";

            }
            catch (Exception ex)
            {
                Logger.Log($"Error al CambiarContrasenia: {ex}");
                ViewBag.MensajeError = "Ha ocurrido un problema. Favor contáctese con el administrador.";
            }

            HttpContext.Session.Remove("UsuarioConectado");
            return View();
        }

        [HttpPost]
        [Fimel.Site.Filters.PermitirSinSesion]
        public ActionResult GuardarNuevaContrasenia(string password1, string password2, string usuarioEncryptado)
        {
            string idUsuario;
            RespuestaAPI response = new RespuestaAPI();
            try
            {
                if (password1 != password2)
                {
                    ViewBag.MensajeError = "Las contraseñas no coinciden"; 
                    return View();
                }

                if (password1.Length < 8)
                {
                    ViewBag.MensajeError = "La contraseña debe tener mínimo 8 caracteres"; 
                    return View();
                }

                idUsuario = Utileria.Decrypt(usuarioEncryptado);
                if (!string.IsNullOrEmpty(idUsuario))
                {
                    Usuarios usuario = APIBase.Get<Usuarios>($"Usuarios/{idUsuario}");
                    usuario.RequiereCambioClave = "N";
                    usuario.Password = password1;
                    Usuarios usuarioPut = APIBase.Put<Usuarios>($"Usuarios/{idUsuario}", usuario);
                    if (usuarioPut != null)
                    {
                        response.Codigo = 200;
                        response.Mensaje = "ACTUALIZADO CORRECTAMENTE";
                    }
                }
                else
                {
                    response.Codigo = 500;
                    response.Mensaje = "ERROR AL ACTUALIZAR USUARIO";
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al Actualizar Ususario: {ex}");
                response.Codigo = 500;
                response.Mensaje = "ERROR AL ACTUALIZAR USUARIO";
            }
            return Json(response);

        }

        [HttpGet]
        [Fimel.Site.Filters.PermitirSinSesion]
        public IActionResult PingSesion()
        {
            try
            {
                var usuario = HttpContext.Session.GetString("UsuarioConectado");

                if (string.IsNullOrEmpty(usuario))
                {
                    return Json(new { estado = "expirada" });
                }

                // Validar que el usuario se pueda deserializar correctamente
                var usuarioObj = new Utileria().ObtenerData<Usuarios>(usuario);
                if (usuarioObj == null)
                {
                    // Limpiar sesión corrupta
                    HttpContext.Session.Remove("UsuarioConectado");
                    HttpContext.Session.Remove("InstitucionSesion");
                    return Json(new { estado = "expirada" });
                }

                HttpContext.Session.SetString("UltimoPing", DateTime.Now.ToString());

                return Json(new { estado = "activa" });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error en PingSesion: {ex.Message}");
                // En caso de error, limpiar sesión y reportar como expirada
                HttpContext.Session.Remove("UsuarioConectado");
                HttpContext.Session.Remove("InstitucionSesion");
                return Json(new { estado = "expirada" });
            }
        }

        protected string ConvertViewToString(string viewName, object model)
        {
            ViewData.Model = model;

            using (var writer = new StringWriter())
            {
                ICompositeViewEngine viewEngine = HttpContext.RequestServices.GetService(typeof(ICompositeViewEngine)) as ICompositeViewEngine;
                ViewEngineResult viewResult = viewEngine.FindView(ControllerContext, viewName, false);

                if (!viewResult.Success)
                {
                    throw new InvalidOperationException($"Could not find view {viewName}");
                }

                ViewContext viewContext = new ViewContext(
                    ControllerContext,
                    viewResult.View,
                    ViewData,
                    TempData,
                    writer,
                    new HtmlHelperOptions()
                );

                viewResult.View.RenderAsync(viewContext);
                return writer.ToString();
            }
        }
    }
}
