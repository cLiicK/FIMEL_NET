using Fimel.Models;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Site.Controllers
{
    /// <summary>Directorio público de profesionales: búsqueda por especialidad (o nombre/tema) y comuna. Sin sesión.</summary>
    [Fimel.Site.Filters.PermitirSinSesion]
    public class ProfesionalesController : Controller
    {
        private readonly APIClient _api;

        public ProfesionalesController(IConfiguration config) => _api = new APIClient(config["API_URL"]);

        public class DirectorioVM
        {
            public string? Q { get; set; }
            public string? Comuna { get; set; }
            public int Pagina { get; set; } = 1;
            public List<PerfilPublico> Resultados { get; set; } = new();
            public List<string> Comunas { get; set; } = new();
            public bool HayMas { get; set; }
        }

        [HttpGet("profesionales")]
        public IActionResult Index(string? q, string? comuna, int pagina = 1)
        {
            var vm = new DirectorioVM { Q = q?.Trim(), Comuna = comuna, Pagina = Math.Max(pagina, 1) };
            try
            {
                vm.Comunas = _api.Get<List<string>>("PerfilesPublicos/Comunas") ?? new();
                string url = $"PerfilesPublicos/Directorio?pagina={vm.Pagina}";
                if (!string.IsNullOrWhiteSpace(vm.Q)) url += $"&q={Uri.EscapeDataString(vm.Q)}";
                if (!string.IsNullOrWhiteSpace(comuna)) url += $"&comuna={Uri.EscapeDataString(comuna)}";
                vm.Resultados = _api.Get<List<PerfilPublico>>(url) ?? new();
                vm.HayMas = vm.Resultados.Count == 20;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Profesionales Index: {ex}");
            }
            return View(vm);
        }
    }
}
