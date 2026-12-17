using Fimel.Models;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Fimel.Site.Filters
{
    /// <summary>
    /// Marca un controller o una acción como accesible sin sesión (páginas públicas, login, webhooks).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class PermitirSinSesionAttribute : Attribute { }

    /// <summary>
    /// Filtro global: toda acción exige usuario en sesión, salvo las marcadas con [PermitirSinSesion].
    /// Sin sesión, una navegación normal va al login (con returnUrl y aviso de sesión caducada) y una llamada
    /// AJAX/fetch recibe 401 con { sesionExpirada = true }, que el _Layout convierte en el modal "Sesión caducada".
    /// Corre antes que cualquier otro filtro para que ninguna acción llegue a ejecutarse con el usuario en null.
    /// </summary>
    public class SesionRequeridaFilter : IActionFilter, IOrderedFilter
    {
        public const string MensajeSesionCaducada = "Tu sesión caducó. Vuelve a iniciar sesión para continuar.";

        public int Order => int.MinValue;

        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.ActionDescriptor.EndpointMetadata.OfType<PermitirSinSesionAttribute>().Any())
                return;

            Usuarios? usuario = new Utileria().ObtenerSesion(context.HttpContext.Session.GetString("UsuarioConectado"));
            if (usuario != null)
                return;

            HttpRequest request = context.HttpContext.Request;

            if (EsLlamadaAsincrona(request))
            {
                context.Result = new JsonResult(new { success = false, sesionExpirada = true, message = MensajeSesionCaducada })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                };
                return;
            }

            // Solo se vuelve a la página pedida si era un GET (un POST de formulario no se puede repetir con un redirect)
            string? returnUrl = HttpMethods.IsGet(request.Method) ? $"{request.PathBase}{request.Path}{request.QueryString}" : null;
            context.Result = new RedirectToActionResult("Login", "Login", new { returnUrl, sesionExpirada = true });
        }

        public void OnActionExecuted(ActionExecutedContext context) { }

        // jQuery manda X-Requested-With; fetch no, pero el navegador marca con Sec-Fetch-Mode = "navigate" solo las navegaciones
        private static bool EsLlamadaAsincrona(HttpRequest request)
        {
            if (request.Headers.XRequestedWith == "XMLHttpRequest")
                return true;

            string modo = request.Headers["Sec-Fetch-Mode"].ToString();
            return !string.IsNullOrEmpty(modo) && !modo.Equals("navigate", StringComparison.OrdinalIgnoreCase);
        }
    }
}
