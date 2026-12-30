using Fimel.Models;
using Fimel.Models.Extensions;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using static Fimel.Models.Enums;

namespace Fimel.Site.Filters
{
    /// <summary>
    /// Un usuario que solo tiene el perfil "Profesional gratuito" usa únicamente su perfil público y sus opiniones.
    /// El menú ya no le muestra lo demás, pero esto evita que entre por URL a ficha clínica, agenda, etc.
    /// </summary>
    public class PlanGratuitoFilter : IActionFilter
    {
        private static readonly HashSet<string> Permitidos = new(StringComparer.OrdinalIgnoreCase)
        {
            "MiPerfil", "Opiniones", "Login", "Error", "Landing",
            // Páginas públicas
            "Perfil", "Profesionales", "Registro", "Opinion", "AgendaPublica", "Agendar", "CitaPaciente", "Consentimiento", "Videoconsulta"
        };

        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.ActionDescriptor is not ControllerActionDescriptor accion) return;

            Usuarios? usuario = new Utileria().ObtenerSesion(context.HttpContext.Session.GetString("UsuarioConectado") ?? string.Empty);
            if (usuario == null || !SoloPlanGratuito(usuario)) return;

            bool esInicio = accion.ControllerName.Equals("Login", StringComparison.OrdinalIgnoreCase)
                            && accion.ActionName.Equals("Inicio", StringComparison.OrdinalIgnoreCase);

            if (Permitidos.Contains(accion.ControllerName) && !esInicio) return;

            if (context.HttpContext.Request.Headers.XRequestedWith == "XMLHttpRequest")
            {
                context.Result = new ObjectResult(new { success = false, message = "Esta función es parte de la cuenta completa de Fimel." }) { StatusCode = 403 };
                return;
            }
            context.Result = new RedirectToActionResult("Index", "MiPerfil", null);
        }

        public void OnActionExecuted(ActionExecutedContext context) { }

        public static bool SoloPlanGratuito(Usuarios usuario) =>
            usuario.TienePerfil(EnumPerfiles.ProfesionalGratuito)
            && !usuario.TieneAlgunPerfil(EnumPerfiles.Administrador, EnumPerfiles.Especialista, EnumPerfiles.Administrativo, EnumPerfiles.SuperAdmin);
    }
}
