using System.Security.Cryptography;
using Fimel.Models;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;
using static Fimel.Models.Enums;

namespace Fimel.Api.Controllers
{
    /// <summary>
    /// Encuestas de opinión de los pacientes sobre la atención del profesional.
    /// Cada profesional ve las suyas; un Administrador ve las de todos los profesionales de su institución.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class EncuestasAtencionController : ControllerBase
    {
        /// <summary>No se manda más de una encuesta por correo al mismo paciente y profesional dentro de estos días.</summary>
        private const int DiasEntreCorreos = 30;

        private readonly FimelDbContext db;

        public EncuestasAtencionController(FimelDbContext context)
        {
            db = context;
        }

        /// <summary>
        /// Link que el profesional comparte con el paciente. Si ya hay uno sin responder y vigente para la misma
        /// consulta (o paciente, si no viene consulta) se reutiliza, para no dejar varias encuestas abiertas.
        /// </summary>
        [HttpPost("GenerarLink")]
        public IActionResult GenerarLink(int usuarioId, int? idPaciente, int? idConsulta)
        {
            try
            {
                Usuarios? profesional = db.Usuarios.Find(usuarioId);
                if (profesional == null) return BadRequest("No se encontró el usuario");

                Pacientes? paciente = null;
                if (idConsulta.HasValue)
                {
                    Consultas? consulta = db.Consultas.Find(idConsulta.Value);
                    if (consulta == null) return BadRequest("No se encontró la consulta");
                    idPaciente = consulta.Id_Paciente;
                }
                if (idPaciente.HasValue)
                {
                    paciente = db.Pacientes.Find(idPaciente.Value);
                    // Solo fichas de la institución del profesional (ver "Pacientes por institución")
                    if (paciente == null || (paciente.IdInstitucion.HasValue && paciente.IdInstitucion != profesional.IdInstitucion))
                        return BadRequest("No se encontró el paciente");
                }

                DateTime ahora = DateTime.Now;
                EncuestaAtencion? existente = db.EncuestasAtencion
                    .Where(e => e.IdProfesional == usuarioId && e.FechaRespuesta == null && e.FechaVencimiento > ahora && e.Vigente == "S"
                             && e.IdConsulta == idConsulta && e.IdPaciente == idPaciente)
                    .OrderByDescending(e => e.Id)
                    .FirstOrDefault();

                if (existente != null && idPaciente.HasValue)
                {
                    // Se renueva el plazo al volver a compartirlo
                    existente.FechaVencimiento = ahora.AddDays(EncuestaAtencion.DiasVigencia);
                    db.SaveChanges();
                    return Ok(existente);
                }

                var encuesta = Nueva(profesional, paciente, idConsulta, EncuestaAtencion.OrigenLink);
                db.EncuestasAtencion.Add(encuesta);
                db.SaveChanges();
                return Ok(encuesta);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EncuestasAtencion GenerarLink: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Encuesta por token, con el profesional y la institución para mostrar en la página pública.</summary>
        [HttpGet("Token/{token}")]
        public IActionResult GetByToken(string token)
        {
            try
            {
                EncuestaAtencion? encuesta = db.EncuestasAtencion.FirstOrDefault(e => e.Token == token && e.Vigente == "S");
                if (encuesta == null) return Ok(null);

                CargarProfesional(encuesta);
                return Ok(encuesta);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EncuestasAtencion GetByToken: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpPost("Responder/{token}")]
        public IActionResult Responder(string token, RespuestaEncuesta respuesta)
        {
            try
            {
                EncuestaAtencion? encuesta = db.EncuestasAtencion.FirstOrDefault(e => e.Token == token && e.Vigente == "S");
                if (encuesta == null) return BadRequest("El link no es válido.");
                if (encuesta.FechaRespuesta != null) return BadRequest("Esta encuesta ya fue respondida. ¡Gracias!");
                if (encuesta.FechaVencimiento < DateTime.Now) return BadRequest("El plazo para responder esta encuesta ya venció.");
                if (respuesta.Calificacion < 1 || respuesta.Calificacion > 5) return BadRequest("Selecciona una calificación de 1 a 5 estrellas.");
                if (respuesta.Recomendacion.HasValue && (respuesta.Recomendacion < 0 || respuesta.Recomendacion > 10)) return BadRequest("La recomendación debe ser de 0 a 10.");
                if (respuesta.ExplicacionClara != null && respuesta.ExplicacionClara is not ("Si" or "EnParte" or "No")) return BadRequest("Respuesta no válida.");

                encuesta.Calificacion = respuesta.Calificacion;
                encuesta.ExplicacionClara = respuesta.ExplicacionClara;
                encuesta.Puntualidad = respuesta.Puntualidad;
                encuesta.Recomendacion = respuesta.Recomendacion;
                encuesta.Comentario = Recortar(respuesta.Comentario, 2000);
                encuesta.FechaRespuesta = DateTime.Now;
                encuesta.Anonimo = respuesta.Anonimo;

                if (respuesta.Anonimo)
                {
                    // Anónimo de verdad: no queda nada que vincule la respuesta con el paciente
                    encuesta.IdPaciente = null;
                    encuesta.IdConsulta = null;
                    encuesta.NombrePaciente = null;
                    encuesta.CorreoPaciente = null;
                }
                else
                {
                    string? nombre = Recortar(respuesta.Nombre, 200);
                    if (!string.IsNullOrWhiteSpace(nombre)) encuesta.NombrePaciente = nombre;
                }

                db.SaveChanges();
                return Ok(true);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EncuestasAtencion Responder: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>
        /// Opiniones respondidas. profesionalId = 0 trae todas las de la institución (solo Administrador);
        /// un usuario sin perfil Administrador siempre ve solo las suyas.
        /// </summary>
        [HttpGet("Resumen")]
        public IActionResult Resumen(int usuarioId, int profesionalId = 0)
        {
            try
            {
                Usuarios? usuario = db.Usuarios.Find(usuarioId);
                if (usuario == null) return BadRequest("No se encontró el usuario");

                bool esAdmin = db.UsuarioPerfil.Any(up => up.UsuarioId == usuarioId && up.Vigente == "S"
                                   && (up.PerfilId == (int)EnumPerfiles.Administrador || up.PerfilId == (int)EnumPerfiles.SuperAdmin))
                               || usuario.IdPerfil == (int)EnumPerfiles.Administrador;

                var resumen = new ResumenOpiniones();

                List<Usuarios> profesionales = new();
                if (esAdmin && usuario.IdInstitucion.HasValue)
                {
                    profesionales = db.Usuarios
                        .Where(u => u.IdInstitucion == usuario.IdInstitucion && u.Vigente == "S")
                        .ToList();
                }
                if (!profesionales.Any(p => p.Id == usuario.Id)) profesionales.Insert(0, usuario);

                List<int> idsVisibles;
                if (!esAdmin) idsVisibles = new List<int> { usuarioId };
                else if (profesionalId == 0) idsVisibles = profesionales.Select(p => p.Id).ToList();
                else if (profesionales.Any(p => p.Id == profesionalId)) idsVisibles = new List<int> { profesionalId };
                else return BadRequest("No puedes ver las opiniones de ese profesional");

                var respondidas = db.EncuestasAtencion
                    .Where(e => idsVisibles.Contains(e.IdProfesional) && e.FechaRespuesta != null && e.Vigente == "S")
                    .OrderByDescending(e => e.FechaRespuesta)
                    .ToList();

                resumen.Total = respondidas.Count;
                resumen.EnviadasSinResponder = db.EncuestasAtencion
                    .Count(e => idsVisibles.Contains(e.IdProfesional) && e.FechaRespuesta == null && e.Vigente == "S");

                if (respondidas.Any())
                {
                    resumen.Promedio = Math.Round(respondidas.Average(e => e.Calificacion ?? 0), 1);

                    var conRecomendacion = respondidas.Where(e => e.Recomendacion.HasValue).ToList();
                    if (conRecomendacion.Any())
                    {
                        double promotores = conRecomendacion.Count(e => e.Recomendacion >= 9);
                        double detractores = conRecomendacion.Count(e => e.Recomendacion <= 6);
                        resumen.Nps = (int)Math.Round((promotores - detractores) * 100 / conRecomendacion.Count);
                    }

                    var conExplicacion = respondidas.Where(e => e.ExplicacionClara != null).ToList();
                    if (conExplicacion.Any())
                        resumen.PorcentajeExplicacionClara = (int)Math.Round(conExplicacion.Count(e => e.ExplicacionClara == "Si") * 100.0 / conExplicacion.Count);

                    var conPuntualidad = respondidas.Where(e => e.Puntualidad.HasValue).ToList();
                    if (conPuntualidad.Any())
                        resumen.PorcentajePuntualidad = (int)Math.Round(conPuntualidad.Count(e => e.Puntualidad == true) * 100.0 / conPuntualidad.Count);
                }

                var nombres = profesionales.ToDictionary(p => p.Id, NombreProfesional);
                resumen.Opiniones = respondidas.Select(e => new OpinionItem
                {
                    FechaRespuesta = e.FechaRespuesta!.Value,
                    Profesional = nombres.TryGetValue(e.IdProfesional, out var n) ? n : string.Empty,
                    Paciente = e.Anonimo ? null : e.NombrePaciente,
                    Anonimo = e.Anonimo,
                    Origen = e.Origen,
                    Calificacion = e.Calificacion ?? 0,
                    ExplicacionClara = e.ExplicacionClara,
                    Puntualidad = e.Puntualidad,
                    Recomendacion = e.Recomendacion,
                    Comentario = e.Comentario
                }).ToList();

                // Solo lo necesario para el selector (sin contraseña ni datos de la cuenta)
                if (esAdmin)
                    resumen.Profesionales = profesionales
                        .Select(p => new Usuarios { Id = p.Id, Nombres = p.Nombres, ApellidoPaterno = p.ApellidoPaterno })
                        .OrderBy(p => p.Nombres)
                        .ToList();

                resumen.EncuestaAutomatica = db.ConfiguracionesUsuario
                    .Where(c => c.Usuario.Id == usuarioId)
                    .Select(c => c.EncuestaAutomatica)
                    .FirstOrDefault();

                return Ok(resumen);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EncuestasAtencion Resumen: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Activa o desactiva el envío automático por correo para el usuario.</summary>
        [HttpPut("EncuestaAutomatica/{usuarioId}")]
        public IActionResult EncuestaAutomatica(int usuarioId, bool activa)
        {
            try
            {
                ConfiguracionUsuario? config = db.ConfiguracionesUsuario.FirstOrDefault(c => c.Usuario.Id == usuarioId);
                if (config == null)
                    return BadRequest("Primero guarda tu configuración en \"Mi configuración\".");

                config.EncuestaAutomatica = activa;
                db.SaveChanges();
                return Ok(true);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EncuestasAtencion EncuestaAutomatica: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>
        /// Crea las encuestas a enviar por correo hoy: consultas grabadas hoy por profesionales con el envío automático
        /// activado, a pacientes con correo, sin otra encuesta del mismo profesional en los últimos 30 días.
        /// Como mucho <paramref name="max"/> por ejecución, para no gatillar el bloqueo por envío masivo del servidor de correo.
        /// </summary>
        [HttpPost("GenerarAutomaticas")]
        public IActionResult GenerarAutomaticas(int max = 40)
        {
            try
            {
                DateTime hoy = DateTime.Today;
                DateTime ahora = DateTime.Now;

                var profesionalesActivos = db.ConfiguracionesUsuario
                    .Where(c => c.EncuestaAutomatica)
                    .Select(c => c.Usuario.Id)
                    .ToList();
                if (!profesionalesActivos.Any()) return Ok(new List<EncuestaAtencion>());

                var consultas = db.Consultas
                    .Where(c => c.Vigente == "S" && c.FechaCreacion >= hoy && c.FechaCreacion < hoy.AddDays(1)
                             && c.UsuarioCreacion.HasValue && profesionalesActivos.Contains(c.UsuarioCreacion.Value))
                    .OrderBy(c => c.FechaCreacion)
                    .ToList();
                if (!consultas.Any()) return Ok(new List<EncuestaAtencion>());

                var idsPacientes = consultas.Select(c => c.Id_Paciente).Distinct().ToList();
                var pacientes = db.Pacientes.Where(p => idsPacientes.Contains(p.Id)).ToDictionary(p => p.Id);
                var idsProfesionales = consultas.Select(c => c.UsuarioCreacion!.Value).Distinct().ToList();
                var profesionales = db.Usuarios.Where(u => idsProfesionales.Contains(u.Id)).ToDictionary(u => u.Id);

                DateTime desde = ahora.AddDays(-DiasEntreCorreos);
                var yaEnviadas = db.EncuestasAtencion
                    .Where(e => e.FechaCreacion >= desde && e.IdPaciente.HasValue && idsProfesionales.Contains(e.IdProfesional))
                    .Select(e => new { e.IdProfesional, e.IdPaciente })
                    .ToList()
                    .Select(x => (x.IdProfesional, x.IdPaciente!.Value))
                    .ToHashSet();

                var nuevas = new List<EncuestaAtencion>();
                foreach (var consulta in consultas)
                {
                    if (nuevas.Count >= max) break;
                    int idProfesional = consulta.UsuarioCreacion!.Value;
                    if (!pacientes.TryGetValue(consulta.Id_Paciente, out var paciente) || !profesionales.TryGetValue(idProfesional, out var profesional))
                        continue;
                    if (string.IsNullOrWhiteSpace(paciente.Email) || !paciente.Email.Contains('@'))
                        continue;
                    if (!yaEnviadas.Add((idProfesional, paciente.Id)))
                        continue;

                    nuevas.Add(Nueva(profesional, paciente, consulta.Id, EncuestaAtencion.OrigenCorreo));
                }

                if (nuevas.Any())
                {
                    db.EncuestasAtencion.AddRange(nuevas);
                    db.SaveChanges();
                    nuevas.ForEach(CargarProfesional);
                }

                return Ok(nuevas);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EncuestasAtencion GenerarAutomaticas: {ex}");
                return StatusCode(500, ex);
            }
        }

        private static EncuestaAtencion Nueva(Usuarios profesional, Pacientes? paciente, int? idConsulta, string origen) => new()
        {
            Token = NuevoToken(),
            IdProfesional = profesional.Id,
            IdInstitucion = profesional.IdInstitucion,
            IdPaciente = paciente?.Id,
            IdConsulta = idConsulta,
            NombrePaciente = paciente == null ? null : Recortar(string.Join(" ", new[] { paciente.Nombres, paciente.PrimerApellido }
                .Where(s => !string.IsNullOrWhiteSpace(s))), 200),
            CorreoPaciente = Recortar(paciente?.Email, 200),
            Origen = origen,
            FechaVencimiento = DateTime.Now.AddDays(EncuestaAtencion.DiasVigencia),
            FechaCreacion = DateTime.Now,
            Vigente = "S"
        };

        /// <summary>Carga el profesional (sin datos de su cuenta) y la institución para la página pública y el correo.</summary>
        private void CargarProfesional(EncuestaAtencion encuesta)
        {
            Usuarios? u = db.Usuarios.Find(encuesta.IdProfesional);
            if (u == null) return;
            encuesta.Profesional = new Usuarios
            {
                Id = u.Id,
                Nombres = u.Nombres,
                ApellidoPaterno = u.ApellidoPaterno,
                Email = u.Email,
                IdInstitucion = u.IdInstitucion
            };
            if (u.IdInstitucion.HasValue)
                encuesta.Institucion = db.Instituciones.Find(u.IdInstitucion.Value);
        }

        private static string NuevoToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

        private static string NombreProfesional(Usuarios u) => $"{u.Nombres} {u.ApellidoPaterno}".Trim();

        private static string? Recortar(string? texto, int largo)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            texto = texto.Trim();
            return texto.Length > largo ? texto[..largo] : texto;
        }
    }
}
