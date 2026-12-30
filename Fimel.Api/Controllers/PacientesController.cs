using Fimel.Models;
using Fimel.Models.Params;
using Fimel.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Fimel.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PacientesController : ControllerBase
    {
        private FimelDbContext db;
        public PacientesController(FimelDbContext context)
        {
            db = context;
        }

        /// <summary>
        /// Acota los pacientes a la institución del usuario indicado: cada institución tiene su propia ficha del paciente
        /// y no ve las fichas (ni consultas, exámenes, documentos, etc.) de otra institución.
        /// Sin usuarioId no se acota (uso interno, p.ej. servicios de cumpleaños). Si el usuario no tiene institución,
        /// solo ve los pacientes que creó él mismo.
        /// </summary>
        private IQueryable<Pacientes> AcotarAInstitucion(IQueryable<Pacientes> query, int? usuarioId)
        {
            if (!usuarioId.HasValue || usuarioId <= 0)
                return query;

            int? idInstitucion = db.Usuarios.Where(u => u.Id == usuarioId).Select(u => u.IdInstitucion).FirstOrDefault();

            return idInstitucion.HasValue
                ? query.Where(x => x.IdInstitucion == idInstitucion)
                : query.Where(x => x.IdInstitucion == null && x.UsuarioCreacion == usuarioId);
        }

        [HttpGet("{id}")]
        public IActionResult Get(int id, [FromQuery] int? usuarioId)
        {
            try
            {
                Pacientes? paciente = AcotarAInstitucion(db.Pacientes, usuarioId).Where(x => x.Id == id && x.Vigente == "S").FirstOrDefault();

                if (paciente == null)
                    return NotFound();

                return Ok(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Paciente Get By Id: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet]
        [Route("GetByRut/{rut}")]
        public IActionResult GetByRut(int rut, [FromQuery] int? usuarioId)
        {
            try
            {
                Pacientes? paciente = AcotarAInstitucion(db.Pacientes, usuarioId).Where(x => x.Rut == rut && x.Vigente == "S").FirstOrDefault();

                if (paciente == null)
                    return NotFound();

                return Ok(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al ObtenerPaciente By Rut: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet]
        [Route("GetByNumeroDocumento/{numDoc}")]
        public IActionResult GetByNumeroDocumento(string numDoc, [FromQuery] int? usuarioId)
        {
            try
            {
                Pacientes? paciente = AcotarAInstitucion(db.Pacientes, usuarioId).Where(x => x.NumeroDocumento == numDoc && x.Vigente == "S").FirstOrDefault();

                if (paciente == null)
                    return NotFound();

                return Ok(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al ObtenerPaciente By NumeroDocumento: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet]
        [Route("GetByInstitucionId/{institucionId}")]
        public IActionResult GetByInstitucionId(int institucionId)
        {
            try
            {
                List<Pacientes> pacientes = db.Pacientes.Where(t => t.IdInstitucion == institucionId && t.Vigente == "S").ToList();

                if (pacientes.Count == 0)
                    return NotFound();

                return Ok(pacientes);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al ObtenerPaciente By InstitucionId: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet]
        [Route("GetByCriteria")]
        public IActionResult GetByCriteria([FromQuery] QueryBuscarPacientes q)
        {
            try
            {
                IQueryable<Pacientes> query = db.Pacientes;

                query = query.Where(x => x.Vigente == "S");

                // Todos los pacientes de la institución del usuario (no solo los que creó él)
                query = AcotarAInstitucion(query, q.UsuarioId);

                if (q.FechaConsultaDesde.HasValue)
                    query = query.Where(x => x.FechaCreacion >= q.FechaConsultaDesde);

                if (q.FechaConsultaHasta.HasValue)
                    query = query.Where(x => x.FechaCreacion <= q.FechaConsultaHasta);


                if (!string.IsNullOrEmpty(q.NumDoc))
                    query = query.Where(x => x.NumeroDocumento == q.NumDoc);

                if (q.Rut.HasValue && q.Rut > 0)
                    query = query.Where(x => x.Rut == q.Rut);

                List<Pacientes> pacientes = query.ToList();

                if (pacientes == null)
                    return NotFound();

                return Ok(pacientes);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Pacientes GetByCriteria: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet]
        [Route("GetByCumpleanos")]
        public IActionResult GetByCumpleanos([FromQuery] int dia, [FromQuery] int mes)
        {
            try
            {
                List<Pacientes> pacientes = db.Pacientes
                    .Where(x => x.Vigente == "S"
                        && x.FechaNacimiento != null
                        && !string.IsNullOrEmpty(x.Email)
                        && x.FechaNacimiento.Value.Day == dia
                        && x.FechaNacimiento.Value.Month == mes)
                    .ToList();

                // Poblar UsuarioConectado con su institución para personalizar el correo
                var userIds = pacientes
                    .Where(p => p.UsuarioCreacion.HasValue)
                    .Select(p => p.UsuarioCreacion!.Value)
                    .Distinct()
                    .ToList();

                var usuarios = db.Usuarios
                    .Where(u => userIds.Contains(u.Id))
                    .ToList();

                var instIds = usuarios
                    .Where(u => u.IdInstitucion.HasValue)
                    .Select(u => u.IdInstitucion!.Value)
                    .Distinct()
                    .ToList();

                var instituciones = db.Instituciones
                    .Where(i => instIds.Contains(i.Id))
                    .ToList();

                foreach (var usuario in usuarios)
                    usuario.Institucion = instituciones.FirstOrDefault(i => i.Id == usuario.IdInstitucion);

                foreach (var paciente in pacientes)
                    paciente.UsuarioConectado = usuarios.FirstOrDefault(u => u.Id == paciente.UsuarioCreacion);

                return Ok(pacientes);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Pacientes GetByCumpleanos: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpPost]
        public IActionResult Post(Pacientes paciente)
        {
            try
            {
                paciente.Vigente = "S";
                paciente.FechaCreacion = DateTime.Now;

                // La ficha queda en la institución de quien la crea
                if (!paciente.IdInstitucion.HasValue && paciente.UsuarioCreacion.HasValue)
                    paciente.IdInstitucion = db.Usuarios.Where(u => u.Id == paciente.UsuarioCreacion).Select(u => u.IdInstitucion).FirstOrDefault();

                db.Pacientes.Add(paciente);
                db.SaveChanges();

                return Ok(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al crear Paciente: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpPut("{id}")]
        public IActionResult Put(int id, Pacientes paciente)
        {
            try
            {
                Pacientes? dbPaciente = db.Pacientes.Find(id);

                if (dbPaciente == null)
                    return BadRequest("No se encontró el Paciente");

                dbPaciente.Rut = paciente.Rut;
                dbPaciente.Dv = paciente.Dv;
                dbPaciente.Nombres = paciente.Nombres;
                dbPaciente.FechaNacimiento = paciente.FechaNacimiento;
                dbPaciente.Direccion = paciente.Direccion;
                dbPaciente.Celular = paciente.Celular;
                dbPaciente.Email = paciente.Email;
                dbPaciente.Nacionalidad = paciente.Nacionalidad;
                dbPaciente.Prevision = paciente.Prevision;
                dbPaciente.AntFamiliares = paciente.AntFamiliares;
                dbPaciente.AntPersonales = paciente.AntPersonales;
                dbPaciente.AntQuirurgicos = paciente.AntQuirurgicos;
                dbPaciente.Tabaco = paciente.Tabaco;
                dbPaciente.DescTabaco = paciente.DescTabaco;
                dbPaciente.Alcohol = paciente.Alcohol;
                dbPaciente.DescAlcohol = paciente.DescAlcohol;
                dbPaciente.Drogas = paciente.Drogas;
                dbPaciente.DescDrogas = paciente.DescDrogas;
                dbPaciente.Alergias = paciente.Alergias;
                dbPaciente.DescAlergias = paciente.DescAlergias;
                dbPaciente.Vigente = "S";
                dbPaciente.Gesta = paciente.Gesta;
                dbPaciente.Parto = paciente.Parto;
                dbPaciente.Aborto = paciente.Aborto;
                dbPaciente.Menarquia = paciente.Menarquia;
                dbPaciente.Menopausia = paciente.Menopausia;
                dbPaciente.Religion = paciente.Religion;
                dbPaciente.RegimenAlimenticio = paciente.RegimenAlimenticio;
                dbPaciente.Medicamentos = paciente.Medicamentos;
                dbPaciente.SexoBiologico = paciente.SexoBiologico;
                dbPaciente.IdentidadGenero = paciente.IdentidadGenero;
                dbPaciente.OrientacionSexual = paciente.OrientacionSexual;
                dbPaciente.PrimerApellido = paciente.PrimerApellido;
                dbPaciente.SegundoApellido = paciente.SegundoApellido;
                dbPaciente.TipoDocumento = paciente.TipoDocumento;
                dbPaciente.NumeroDocumento = paciente.NumeroDocumento;
                dbPaciente.GrupoRH = paciente.GrupoRH;
                dbPaciente.Inmunizaciones = paciente.Inmunizaciones;

                db.SaveChanges();

                return Ok(dbPaciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al actualizar Paciente: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpDelete("{id}")]
        public bool Delete(int id)
        {
            try
            {
                Pacientes? dbPaciente = db.Pacientes.Find(id);
                if (dbPaciente == null)
                    return false;

                List<Consultas>? dbConsultas = db.Consultas.Where(x => x.Id_Paciente == dbPaciente.Id).ToList();

                foreach (var consulta in dbConsultas)
                {
                    consulta.Vigente = "N";
                    db.SaveChanges();
                }

                dbPaciente.Vigente = "N";
                
                db.SaveChanges();

                return true;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error Pacientes Delete: {ex}");
                return false;
            }
        }

    }
}
