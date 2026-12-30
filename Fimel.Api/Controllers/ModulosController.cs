using Fimel.Models;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ModulosController : ControllerBase
    {
        private readonly FimelDbContext db;
        public ModulosController(FimelDbContext context) => db = context;

        [HttpGet]
        [Route("GetAll")]
        public IActionResult GetAll()
        {
            try
            {
                var lista = db.Modulos
                    .Where(x => x.Vigente == "S")
                    .OrderBy(x => x.Orden)
                    .ToList();
                return Ok(lista);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error GetAll Modulos: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpPost]
        public IActionResult Post(Modulos modulo)
        {
            try
            {
                modulo.Vigente = "S";
                modulo.FechaCreacion = DateTime.Now;
                db.Modulos.Add(modulo);
                db.SaveChanges();
                return Ok(modulo);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error POST Modulo: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpPut("{id}")]
        public IActionResult Put(int id, Modulos modulo)
        {
            try
            {
                var db_ = db.Modulos.Find(id);
                if (db_ == null) return NotFound();
                db_.Nombre = modulo.Nombre;
                db_.Controller = modulo.Controller;
                db_.Accion = modulo.Accion;
                db_.Orden = modulo.Orden;
                db_.IdPadre = modulo.IdPadre;
                db.SaveChanges();
                return Ok(db_);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PUT Modulo: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Crea un grupo del menú: un módulo sin Controller/Accion que agrupa a otros.</summary>
        [HttpPost("Grupo")]
        public IActionResult PostGrupo([FromQuery] string nombre, [FromQuery] int orden)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(nombre)) return BadRequest("El grupo necesita un nombre.");
                var grupo = new Modulos
                {
                    Nombre = nombre.Trim(),
                    Controller = string.Empty,
                    Accion = string.Empty,
                    Orden = orden,
                    Vigente = "S",
                    FechaCreacion = DateTime.Now
                };
                db.Modulos.Add(grupo);
                db.SaveChanges();
                return Ok(grupo);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error POST Grupo Modulo: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Mueve un módulo a un grupo del menú (idPadre = 0 lo deja fuera de todo grupo).</summary>
        [HttpPut("{id}/Padre/{idPadre}")]
        public IActionResult PutPadre(int id, int idPadre)
        {
            try
            {
                var db_ = db.Modulos.Find(id);
                if (db_ == null) return NotFound();
                if (idPadre == id) return BadRequest("Un módulo no puede ser su propio grupo.");
                if (idPadre != 0)
                {
                    var padre = db.Modulos.Find(idPadre);
                    if (padre == null || padre.Vigente != "S" || padre.IdPadre != null || !string.IsNullOrEmpty(padre.Controller))
                        return BadRequest("El grupo no existe o no es un grupo.");
                }
                db_.IdPadre = idPadre == 0 ? null : idPadre;
                db.SaveChanges();
                return Ok(db_);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PUT Padre Modulo: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            try
            {
                var db_ = db.Modulos.Find(id);
                if (db_ == null) return NotFound();
                db_.Vigente = "N";
                db.SaveChanges();
                return Ok(true);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error DELETE Modulo: {ex}");
                return StatusCode(500, ex);
            }
        }
    }
}
