using Fimel.Models;
using Fimel.Models.Integraciones;
using Fimel.Models.Params;
using Fimel.Site.ViewModels;
using Fimel.Utils;
using Fimel.Utils.Almacenamiento;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using static Fimel.Models.Enums;

namespace Fimel.Site.Controllers
{
    public class PacientesController : Controller
    {
        private readonly APIClient APIBase;
        private readonly IAlmacenamientoArchivos almacenamiento;

        public PacientesController(IConfiguration config, IAlmacenamientoArchivos almacenamiento)
        {
            APIBase = new APIClient(config["API_URL"]);
            this.almacenamiento = almacenamiento;
        }

        /// <summary>Id del usuario en sesión: la API lo usa para acotar las búsquedas de pacientes a su institución.</summary>
        private int? IdUsuarioSesion() => new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"))?.Id;

        /// <summary>True si hay sesión y el paciente pertenece a la institución del usuario conectado.</summary>
        private bool PuedeVerPaciente(int idPaciente)
        {
            int? idUsuario = IdUsuarioSesion();
            if (idUsuario == null) return false;
            return APIBase.Get<Pacientes>($"Pacientes/{idPaciente}?usuarioId={idUsuario}") != null;
        }


        public ActionResult FichaPaciente()
        {
            return View();
        }

        public ActionResult HistorialPacientes()
        {
            return View();
        }

        [HttpGet]
        public ActionResult ObtenerHistorial(QueryBuscarPacientes query)
        {
            try
            {
                Usuarios usuario = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));

                query.UsuarioId = usuario.Id;
                List<Pacientes> pacientes = APIBase.Get<List<Pacientes>>("Pacientes/GetByCriteria", query);

                return Json(new { success = true, data = pacientes ?? new List<Pacientes>() });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al Obtener Historial: {ex}");
                return null;
            }
        }

        public ActionResult DetallePaciente(string idEncrypted)
        {
            try
            {
                string idPaciente = new Utileria().DesencryptarBase64(idEncrypted);

                Pacientes paciente = APIBase.Get<Pacientes>($"Pacientes/{Convert.ToInt32(idPaciente)}?usuarioId={IdUsuarioSesion()}");

                return View(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al cargar el DetallePaciente: {ex}");
                return null;
            }
        }

        public JsonResult BuscarPaciente(int rutPaciente)
        {
            try
            {
                Pacientes paciente = APIBase.Get<Pacientes>($"Pacientes/GetByRut/{rutPaciente}?usuarioId={IdUsuarioSesion()}");
                if (paciente == null) { paciente = new Pacientes(); }
                paciente.UsuarioConectado = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));
                return Json(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al Buscar Paciente: {ex}");
                return null;
            }
        }

        public JsonResult BuscarPacientePorNumDocumento(string numDoc)
        {
            try
            {
                Pacientes paciente = APIBase.Get<Pacientes>($"Pacientes/GetByNumeroDocumento/{numDoc}?usuarioId={IdUsuarioSesion()}");
                if (paciente == null) { paciente = new Pacientes(); }
                paciente.UsuarioConectado = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));
                return Json(paciente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al Buscar Paciente Por Num Documento: {ex}");
                return null;
            }
        }

        public JsonResult GrabarNuevoPaciente(string datosPaciente)
        {
            Usuarios usuarioConectado = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));
            RespuestaAPI response = new RespuestaAPI();

            try
            {
                Pacientes nuevoPaciente = JsonConvert.DeserializeObject<Pacientes>(datosPaciente);

                Pacientes exist = APIBase.Get<Pacientes>($"Pacientes/GetByRut/{nuevoPaciente.Rut}?usuarioId={IdUsuarioSesion()}");

                if (exist != null)
                {
                    response.Codigo = 500;
                    response.Mensaje = "El Rut ingresado ya existe";
                    return Json(response);
                }

                nuevoPaciente.UsuarioCreacion = usuarioConectado.Id;
                nuevoPaciente = APIBase.Post<Pacientes>($"Pacientes", nuevoPaciente);
                if (nuevoPaciente != null)
                {
                    //Session["PacienteConsultado"] = nuevoPaciente;
                    response.Codigo = 200;
                    response.Mensaje = "CREADO CORRECTAMENTE";
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al crear paciente: {ex}");
                response.Codigo = 500;
                response.Mensaje = "ERROR AL CREAR PACIENTE";
            }
            return Json(response);
        }

        public JsonResult ActualizarPaciente(string datosPaciente)
        {
            RespuestaAPI response = new RespuestaAPI();
            try
            {
                Pacientes paciente = JsonConvert.DeserializeObject<Pacientes>(datosPaciente);
                Pacientes pacienteConsultado = null;
                if (paciente.TipoDocumento == EnumTiposDocumento.RUT.ToString())
                {
                    pacienteConsultado = APIBase.Get<Pacientes>($"Pacientes/GetByRut/{paciente.Rut.Value}?usuarioId={IdUsuarioSesion()}");
                }
                else
                {
                    pacienteConsultado = APIBase.Get<Pacientes>($"Pacientes/GetByNumeroDocumento/{paciente.NumeroDocumento}?usuarioId={IdUsuarioSesion()}");
                }

                paciente.Id = pacienteConsultado.Id;
                paciente.FechaCreacion = pacienteConsultado.FechaCreacion;
                paciente.UsuarioCreacion = pacienteConsultado.UsuarioCreacion;

                APIBase.Put<Pacientes>($"Pacientes/{paciente.Id}", paciente);
                if (paciente != null)
                {
                    response.Codigo = 200;
                    response.Mensaje = "ACTUALIZADO CORRECTAMENTE";
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al actualizar paciente: {ex}");
                response.Codigo = 500;
                response.Mensaje = "ERROR AL ACTUALIZAR PACIENTE";
            }
            return Json(response);
        }

        public ActionResult EliminarPaciente(int idPaciente)
        {
            try
            {
                bool response = APIBase.Delete<bool>($"Pacientes/{idPaciente}");

                return Json(new { success = response });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EliminarPaciente: {ex}");
                return null;
            }
        }

        [HttpGet]
        public ActionResult ObtenerProximosControles(DateTime? fechaDesde, DateTime? fechaHasta)
        {
            try
            {
                Usuarios usuario = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));
                if (usuario == null) return Json(new { success = false });

                string desde = (fechaDesde ?? DateTime.Today).ToString("yyyy-MM-dd");
                string hasta = (fechaHasta ?? DateTime.Today.AddDays(30)).ToString("yyyy-MM-dd");

                List<Consultas> controles = APIBase.Get<List<Consultas>>(
                    $"Consultas/GetProximosControles?idUsuario={usuario.Id}&fechaDesde={desde}&fechaHasta={hasta}");

                return Json(new { success = true, data = controles ?? new List<Consultas>() });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error ObtenerProximosControles: {ex}");
                return Json(new { success = false, data = new List<object>() });
            }
        }

        [HttpPost]
        public ActionResult EnviarCorreoProximoControl(int idConsulta)
        {
            try
            {
                Usuarios usuarioConectado = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));

                Consultas consulta = APIBase.Get<Consultas>($"Consultas/{idConsulta}");
                if (consulta == null || !consulta.FechaProximoControl.HasValue)
                    return Json(new { success = false, message = "Consulta no encontrada o sin fecha de próximo control." });

                Pacientes paciente = APIBase.Get<Pacientes>($"Pacientes/{consulta.Id_Paciente}");
                if (paciente == null || string.IsNullOrEmpty(paciente.Email))
                    return Json(new { success = false, message = "El paciente no tiene correo registrado." });

                string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "mails", "correo-proximo-control.html");
                string logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "logo_fimel_correo.png");

                if (!System.IO.File.Exists(templatePath))
                    return Json(new { success = false, message = "Plantilla de correo no encontrada." });

                string templateHtml = System.IO.File.ReadAllText(templatePath);
                string nombreCompleto = $"{paciente.Nombres} {paciente.PrimerApellido}".Trim();
                string fechaFormateada = consulta.FechaProximoControl.Value.ToString("dd/MM/yyyy");
                string nombreProfesional = $"{usuarioConectado.Nombres} {usuarioConectado.ApellidoPaterno}".Trim();

                Instituciones? institucion = null;
                if (usuarioConectado.IdInstitucion.HasValue)
                    institucion = APIBase.Get<Instituciones>($"Instituciones/{usuarioConectado.IdInstitucion}");

                string remitente = institucion?.RazonSocial ?? "FIMEL";

                string cuerpo = templateHtml
                    .Replace("{{nombre_paciente}}", nombreCompleto)
                    .Replace("{{fecha_proximo_control}}", fechaFormateada)
                    .Replace("{{nombre_profesional}}", nombreProfesional)
                    .Replace("{{nombre_institucion}}", remitente);

                string logoEfectivo = logoPath;
                string? logoTempPath = null;

                if (!string.IsNullOrEmpty(institucion?.Logo))
                {
                    logoTempPath = Path.Combine(Path.GetTempPath(), $"logo_inst_{usuarioConectado.IdInstitucion}.png");
                    System.IO.File.WriteAllBytes(logoTempPath, Convert.FromBase64String(institucion.Logo));
                    logoEfectivo = logoTempPath;
                }

                var imagenesCorreo = new List<(string Path, string ContentId, string Mime)>
                {
                    (logoEfectivo, "logoImage", "image/png")
                };

                var correo = new EnvioCorreo
                {
                    Destinatarios = new List<string> { paciente.Email },
                    Asunto = $"Recordatorio: tu próximo control es el {fechaFormateada}",
                    CuerpoCorreo = cuerpo
                };

                new Utileria().EnviarCorreo(correo, imagenesCorreo, remitente);

                if (logoTempPath != null && System.IO.File.Exists(logoTempPath))
                    System.IO.File.Delete(logoTempPath);

                return Json(new { success = true, message = $"Correo enviado a {paciente.Email}" });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EnviarCorreoProximoControl: {ex}");
                return Json(new { success = false, message = "Error al enviar el correo." });
            }
        }

        [HttpGet]
        public ActionResult ObtenerExamenes(int idPaciente)
        {
            try
            {
                if (!PuedeVerPaciente(idPaciente))
                    return Json(new { success = false, data = new List<object>() });

                var examenes = APIBase.Get<List<ExamenPaciente>>($"ExamenesPaciente/{idPaciente}");
                return Json(new { success = true, data = examenes ?? new List<ExamenPaciente>() });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error ObtenerExamenes: {ex}");
                return Json(new { success = false, data = new List<object>() });
            }
        }

        [HttpPost]
        public async Task<ActionResult> GuardarExamen(int idPaciente, string descripcion, string fecha, IFormFile? archivo)
        {
            string? claveSubida = null;
            try
            {
                if (!PuedeVerPaciente(idPaciente))
                    return Json(new { success = false, message = "No tiene acceso a este paciente." });

                var examen = new ExamenPaciente
                {
                    IdPaciente = idPaciente,
                    Descripcion = descripcion,
                    Fecha = DateTime.Parse(fecha)
                };

                if (archivo != null && archivo.Length > 0)
                {
                    using var ms = new MemoryStream();
                    archivo.CopyTo(ms);

                    // Exámenes pesados (fotos, escaneos): se baja la calidad hasta ~300 KB.
                    var comprimido = CompresorArchivos.Comprimir(ms.ToArray(), archivo.ContentType, archivo.FileName);
                    if (comprimido.Comprimido)
                        Logger.Log($"GuardarExamen: '{archivo.FileName}' comprimido de {archivo.Length / 1024} KB a {comprimido.Contenido.Length / 1024} KB.");

                    examen.NombreArchivo = comprimido.NombreArchivo;
                    examen.MimeType = comprimido.MimeType;
                    examen.TamanoBytes = comprimido.Contenido.Length;

                    if (almacenamiento.Disponible)
                    {
                        // R2: la BD guarda solo la clave; el archivo nunca pasa por la API.
                        claveSubida = AlmacenamientoArchivos.ClaveExamen(idPaciente, comprimido.NombreArchivo);
                        await almacenamiento.SubirAsync(claveSubida, comprimido.Contenido, comprimido.MimeType);
                        examen.RutaArchivo = claveSubida;
                    }
                    else
                    {
                        examen.ContenidoArchivo = Convert.ToBase64String(comprimido.Contenido);
                    }
                }

                if (APIBase.Post<ExamenPaciente>("ExamenesPaciente", examen) == null)
                    throw new Exception("La API no guardó el examen.");

                return Json(new { success = true, message = "Examen guardado correctamente." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error GuardarExamen: {ex}");
                // Si el archivo alcanzó a subir pero el registro no se guardó, no se deja huérfano en el bucket.
                if (claveSubida != null)
                {
                    try { await almacenamiento.EliminarAsync(claveSubida); }
                    catch (Exception exDel) { Logger.Log($"GuardarExamen: no se pudo eliminar '{claveSubida}' tras el error: {exDel.Message}"); }
                }
                return Json(new { success = false, message = "Error al guardar el examen." });
            }
        }

        [HttpPost]
        public async Task<ActionResult> EliminarExamen(int id)
        {
            try
            {
                ExamenPaciente examen = APIBase.Get<ExamenPaciente>($"ExamenesPaciente/GetById/{id}");
                if (examen == null || !PuedeVerPaciente(examen.IdPaciente))
                    return Json(new { success = false });

                APIBase.Delete<bool>($"ExamenesPaciente/{id}");

                if (!string.IsNullOrEmpty(examen.RutaArchivo) && almacenamiento.Disponible)
                {
                    try { await almacenamiento.EliminarAsync(examen.RutaArchivo); }
                    catch (Exception exDel) { Logger.Log($"EliminarExamen: registro {id} eliminado, pero no el archivo '{examen.RutaArchivo}': {exDel.Message}"); }
                }
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EliminarExamen: {ex}");
                return Json(new { success = false });
            }
        }

        /// <summary>
        /// Valida que el usuario en sesión pueda ver al paciente y entrega el archivo: si está en R2 redirige a una
        /// URL firmada de pocos minutos (el bucket es privado); si sigue en la BD (Base64) lo devuelve directo.
        /// </summary>
        [HttpGet]
        public ActionResult DescargarExamen(int id)
        {
            try
            {
                ExamenPaciente examen = APIBase.Get<ExamenPaciente>($"ExamenesPaciente/GetById/{id}");
                if (examen == null || !PuedeVerPaciente(examen.IdPaciente))
                    return NotFound();

                string nombre = examen.NombreArchivo ?? "archivo";
                string mime = examen.MimeType ?? "application/octet-stream";

                if (!string.IsNullOrEmpty(examen.RutaArchivo))
                {
                    if (!almacenamiento.Disponible)
                    {
                        Logger.Log($"DescargarExamen: el examen {id} está en R2 ('{examen.RutaArchivo}') pero AlmacenamientoArchivos no está configurado.");
                        return NotFound();
                    }
                    Response.Headers.CacheControl = "no-store";
                    return Redirect(almacenamiento.UrlFirmada(examen.RutaArchivo, nombre, mime, descargar: true));
                }

                if (string.IsNullOrEmpty(examen.ContenidoArchivo))
                    return NotFound();

                byte[] bytes = Convert.FromBase64String(examen.ContenidoArchivo);
                return File(bytes, mime, nombre);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error DescargarExamen: {ex}");
                return NotFound();
            }
        }

        [HttpGet]
        public ActionResult ObtenerRecordatorios(int idPaciente)
        {
            try
            {
                var recordatorios = APIBase.Get<List<Recordatorio>>($"Recordatorios/GetByPaciente/{idPaciente}");
                return Json(new { success = true, data = recordatorios ?? new List<Recordatorio>() });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error ObtenerRecordatorios: {ex}");
                return Json(new { success = false, data = new List<object>() });
            }
        }

        [HttpPost]
        public ActionResult GuardarRecordatorioManual(int idPaciente, string titulo, string cuerpo, string repetirCada, string fechaInicio)
        {
            try
            {
                Usuarios usuarioConectado = new Utileria().ObtenerSesion(HttpContext.Session.GetString("UsuarioConectado"));
                if (usuarioConectado == null)
                    return Json(new { success = false, message = "Usuario no autenticado." });

                var nuevo = new Recordatorio
                {
                    IdPaciente = idPaciente,
                    Titulo = titulo,
                    Cuerpo = cuerpo,
                    RepetirCada = repetirCada,
                    FechaProximoEnvio = DateTime.Parse(fechaInicio),
                    UsuarioCreacion = usuarioConectado.Id
                };

                APIBase.Post<Recordatorio>("Recordatorios", nuevo);
                return Json(new { success = true, message = "Recordatorio creado correctamente." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error GuardarRecordatorioManual: {ex}");
                return Json(new { success = false, message = "Error al guardar el recordatorio." });
            }
        }

        [HttpPost]
        public ActionResult EliminarRecordatorio(int id)
        {
            try
            {
                bool eliminado = APIBase.Delete<bool>($"Recordatorios/{id}");
                return Json(new { success = eliminado });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error EliminarRecordatorio: {ex}");
                return Json(new { success = false });
            }
        }

        public ActionResult Documentos()
        {
            return View();
        }

        [HttpPost]
        public ActionResult GrabarDocumentos(string archivosAdjuntos)
        {
            return View();
        }
    }
}
