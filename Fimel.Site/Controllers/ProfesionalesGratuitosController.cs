using System.Text;
using Fimel.Models;
using Fimel.Site.Filters;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;
using static Fimel.Models.Enums;

namespace Fimel.Site.Controllers
{
    /// <summary>Administración (SuperAdmin): profesionales del plan gratuito, exportación y activación de la cuenta completa.</summary>
    [RequierePerfil(EnumPerfiles.SuperAdmin)]
    public class ProfesionalesGratuitosController : Controller
    {
        private readonly APIClient APIBase;
        private readonly IConfiguration config;

        public ProfesionalesGratuitosController(IConfiguration config)
        {
            this.config = config;
            APIBase = new APIClient(config["API_URL"]);
        }

        public IActionResult Index()
        {
            var lista = APIBase.Get<List<ProfesionalGratuitoItem>>("PerfilesPublicos/Gratuitos") ?? new();
            string url = config["URL_SITIO"] ?? $"{Request.Scheme}://{Request.Host}{Request.PathBase}/";
            ViewBag.UrlBase = url.EndsWith('/') ? url : url + "/";
            return View(lista);
        }

        /// <summary>CSV (separado por ; y con BOM, para que Excel en español lo abra con tildes y columnas).</summary>
        public IActionResult Exportar()
        {
            var lista = APIBase.Get<List<ProfesionalGratuitoItem>>("PerfilesPublicos/Gratuitos") ?? new();
            var sb = new StringBuilder();
            sb.AppendLine("Nombre;RUT;Correo;Teléfono;Profesión;Especialidad;Región;Comuna;Fecha registro;Correo confirmado;Pidió cuenta completa;Opiniones;Promedio;Perfil");
            string Campo(string? s) => "\"" + (s ?? string.Empty).Replace("\"", "\"\"") + "\"";
            foreach (var p in lista)
            {
                sb.AppendLine(string.Join(";", new[]
                {
                    Campo(p.Nombre), Campo(p.Rut), Campo(p.Email), Campo(p.Telefono), Campo(p.Profesion), Campo(p.Especialidad),
                    Campo(p.Region), Campo(p.Comuna), Campo(p.FechaRegistro?.ToString("dd-MM-yyyy HH:mm")),
                    p.CorreoConfirmado ? "Sí" : "No", Campo(p.FechaSolicitudPlanCompleto?.ToString("dd-MM-yyyy")),
                    p.TotalOpiniones.ToString(), Campo(p.Promedio?.ToString("0.0")), Campo(p.Slug == null ? null : $"/p/{p.Slug}")
                }));
            }
            byte[] bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"profesionales-gratuitos-{DateTime.Now:yyyyMMdd}.csv");
        }

        [HttpPost]
        public IActionResult Activar(int idUsuario)
        {
            try
            {
                ResultadoApi? r = APIBase.Post<ResultadoApi?, object>($"PerfilesPublicos/Activar/{idUsuario}", new { });
                return Json(new { success = r?.Ok == true, message = r?.Mensaje ?? "No se pudo activar la cuenta." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error ProfesionalesGratuitos Activar: {ex}");
                return Json(new { success = false, message = "No se pudo activar la cuenta." });
            }
        }
    }
}
