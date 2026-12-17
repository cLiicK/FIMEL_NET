using Microsoft.AspNetCore.Mvc;

namespace Fimel.Site.Controllers
{
    [Fimel.Site.Filters.PermitirSinSesion]
    public class ErrorController : Controller
    {
        public IActionResult Error()
        {
            return View("ErrorGenerico");
        }
    }
}
