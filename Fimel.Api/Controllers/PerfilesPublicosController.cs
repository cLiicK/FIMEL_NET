using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fimel.Models;
using Fimel.Utils;
using Microsoft.AspNetCore.Mvc;
using static Fimel.Models.Enums;

namespace Fimel.Api.Controllers
{
    /// <summary>
    /// Perfil público de los profesionales (gratuitos y de cuenta completa), directorio, registro gratuito
    /// y opiniones que se muestran en el perfil.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class PerfilesPublicosController : ControllerBase
    {
        private const int DiasEntreOpinionesPublicas = 30;
        private readonly FimelDbContext db;

        public PerfilesPublicosController(FimelDbContext context)
        {
            db = context;
        }

        // ---------------------------------------------------------------- Mi perfil

        /// <summary>Perfil del usuario; si aún no tiene, uno nuevo (sin guardar) con sus datos de cuenta.</summary>
        [HttpGet("Mio/{usuarioId}")]
        public IActionResult GetMio(int usuarioId)
        {
            try
            {
                Usuarios? usuario = db.Usuarios.Find(usuarioId);
                if (usuario == null) return Ok(null);

                PerfilPublico? perfil = db.PerfilesPublicos.FirstOrDefault(p => p.IdUsuario == usuarioId);
                if (perfil == null)
                {
                    string nombre = NombreCompleto(usuario);
                    string? titulo = db.ConfiguracionesUsuario.Where(c => c.Usuario.Id == usuarioId).Select(c => c.TituloProfesional).FirstOrDefault();
                    perfil = new PerfilPublico
                    {
                        IdUsuario = usuarioId,
                        NombreMostrar = nombre,
                        Profesion = titulo,
                        EmailContacto = usuario.Email,
                        Slug = SlugDisponible(nombre, null),
                        Publicado = false
                    };
                }
                perfil.TokenConfirmacion = null;
                perfil.EsGratuito = EsGratuito(usuarioId);
                return Ok(perfil);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos GetMio: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Crea o actualiza el perfil. Foto: null = sin cambios, "" = quitarla, Base64 = nueva.</summary>
        [HttpPost("Mio/{usuarioId}/Guardar")]
        public IActionResult GuardarMio(int usuarioId, PerfilPublico datos)
        {
            try
            {
                if (db.Usuarios.Find(usuarioId) == null) return Ok(new ResultadoApi { Mensaje = "No se encontró el usuario." });

                string slug = NormalizarSlug(datos.Slug);
                if (slug.Length < 3) return Ok(new ResultadoApi { Mensaje = "La dirección de tu perfil debe tener al menos 3 letras o números." });
                if (db.PerfilesPublicos.Any(p => p.Slug == slug && p.IdUsuario != usuarioId))
                    return Ok(new ResultadoApi { Mensaje = "Esa dirección ya la usa otro profesional. Prueba con otra." });
                if (string.IsNullOrWhiteSpace(datos.NombreMostrar)) return Ok(new ResultadoApi { Mensaje = "Ingresa tu nombre." });
                if (string.IsNullOrWhiteSpace(datos.Profesion)) return Ok(new ResultadoApi { Mensaje = "Ingresa tu profesión." });

                List<PrestacionPerfil> prestaciones;
                try { prestaciones = JsonSerializer.Deserialize<List<PrestacionPerfil>>(datos.Prestaciones ?? "[]") ?? new(); }
                catch { return Ok(new ResultadoApi { Mensaje = "Las prestaciones no son válidas." }); }
                prestaciones = prestaciones
                    .Where(p => !string.IsNullOrWhiteSpace(p.Nombre))
                    .Take(30)
                    .Select(p => new PrestacionPerfil
                    {
                        Nombre = Recortar(p.Nombre, 150)!,
                        Modalidad = p.Modalidad is "Presencial" or "Online" or "Ambas" ? p.Modalidad : null,
                        PrecioDesde = p.PrecioDesde is > 0 ? p.PrecioDesde : null,
                        PrecioHasta = p.PrecioHasta is > 0 ? p.PrecioHasta : null,
                        Detalle = Recortar(p.Detalle, 300)
                    }).ToList();

                if (datos.Foto != null && datos.Foto.Length > 700_000)
                    return Ok(new ResultadoApi { Mensaje = "La foto es demasiado grande." });

                PerfilPublico? perfil = db.PerfilesPublicos.FirstOrDefault(p => p.IdUsuario == usuarioId);
                if (perfil == null)
                {
                    perfil = new PerfilPublico { IdUsuario = usuarioId, Vigente = "S", FechaCreacion = DateTime.Now };
                    db.PerfilesPublicos.Add(perfil);
                }

                perfil.Slug = slug;
                perfil.NombreMostrar = Recortar(datos.NombreMostrar, 200);
                perfil.Profesion = Recortar(datos.Profesion, 100);
                perfil.Especialidad = Recortar(datos.Especialidad, 200);
                perfil.Descripcion = Recortar(datos.Descripcion, 4000);
                perfil.Formacion = Recortar(datos.Formacion, 2000);
                perfil.Temas = Recortar(string.Join(", ", (datos.Temas ?? string.Empty).Split(',').Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(20)), 1000);
                perfil.AtiendeA = Recortar(datos.AtiendeA, 200);
                perfil.Presencial = datos.Presencial;
                perfil.Online = datos.Online;
                perfil.Region = Recortar(datos.Region, 100);
                perfil.Comuna = Recortar(datos.Comuna, 100);
                perfil.Direccion = Recortar(datos.Direccion, 300);
                perfil.Telefono = Recortar(datos.Telefono, 30);
                perfil.EmailContacto = Recortar(datos.EmailContacto, 200);
                perfil.FormasPago = Recortar(datos.FormasPago, 300);
                perfil.Prestaciones = JsonSerializer.Serialize(prestaciones);
                perfil.Publicado = datos.Publicado;
                if (datos.Foto != null) perfil.Foto = datos.Foto.Length == 0 ? null : datos.Foto;
                perfil.FechaActualizacion = DateTime.Now;

                db.SaveChanges();
                return Ok(new ResultadoApi { Ok = true, Id = perfil.Id, Dato = perfil.Slug, Mensaje = "Perfil guardado." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos GuardarMio: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpPost("SolicitarPlanCompleto/{usuarioId}")]
        public IActionResult SolicitarPlanCompleto(int usuarioId)
        {
            try
            {
                PerfilPublico? perfil = db.PerfilesPublicos.FirstOrDefault(p => p.IdUsuario == usuarioId);
                if (perfil == null) return Ok(new ResultadoApi { Mensaje = "Primero guarda tu perfil." });
                perfil.FechaSolicitudPlanCompleto = DateTime.Now;
                db.SaveChanges();
                return Ok(new ResultadoApi { Ok = true });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos SolicitarPlanCompleto: {ex}");
                return StatusCode(500, ex);
            }
        }

        // ---------------------------------------------------------------- Público

        /// <summary>Perfil publicado (sin la foto, que se pide aparte) con su promedio y si tiene agenda en línea.</summary>
        [HttpGet("Slug/{slug}")]
        public IActionResult GetBySlug(string slug)
        {
            try
            {
                PerfilPublico? perfil = PerfilVisible(slug);
                if (perfil == null) return Ok(null);

                var calificaciones = OpinionesVisibles(perfil.IdUsuario).Select(e => e.Calificacion ?? 0).ToList();
                perfil.TotalOpiniones = calificaciones.Count;
                perfil.PromedioCalificacion = calificaciones.Any() ? Math.Round(calificaciones.Average(), 1) : null;
                perfil.EsGratuito = EsGratuito(perfil.IdUsuario);
                if (!perfil.EsGratuito)
                    perfil.TokenAgenda = db.ConfiguracionesUsuario.Where(c => c.Usuario.Id == perfil.IdUsuario).Select(c => c.TokenPublico).FirstOrDefault();

                return Ok(SinDatosInternos(perfil));
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos GetBySlug: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet("Foto/{slug}")]
        public IActionResult GetFoto(string slug)
        {
            try
            {
                string? foto = db.PerfilesPublicos.Where(p => p.Slug == slug && p.Publicado && p.Vigente == "S").Select(p => p.Foto).FirstOrDefault();
                return Ok(new ResultadoApi { Ok = foto != null, Dato = foto });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos GetFoto: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet("Opiniones/{slug}")]
        public IActionResult GetOpiniones(string slug, int cantidad = 50)
        {
            try
            {
                PerfilPublico? perfil = PerfilVisible(slug);
                if (perfil == null) return Ok(new List<OpinionPublica>());

                var opiniones = OpinionesVisibles(perfil.IdUsuario)
                    .OrderByDescending(e => e.FechaRespuesta)
                    .Take(Math.Clamp(cantidad, 1, 200))
                    .ToList()
                    .Select(e => new OpinionPublica
                    {
                        Autor = e.Anonimo ? "Anónimo" : NombreCorto(e.NombrePaciente),
                        Verificada = e.Verificada,
                        Calificacion = e.Calificacion ?? 0,
                        Comentario = e.Comentario,
                        Fecha = e.FechaRespuesta!.Value
                    }).ToList();

                return Ok(opiniones);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos GetOpiniones: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Busca perfiles publicados por texto (nombre, profesión, especialidad o temas) y comuna.</summary>
        [HttpGet("Directorio")]
        public IActionResult Directorio(string? q, string? comuna, int pagina = 1)
        {
            try
            {
                const int porPagina = 20;
                var consulta = PerfilesVisibles();

                if (!string.IsNullOrWhiteSpace(comuna))
                    consulta = consulta.Where(p => p.Comuna == comuna);

                if (!string.IsNullOrWhiteSpace(q))
                {
                    foreach (string palabra in q.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
                    {
                        string w = palabra;
                        consulta = consulta.Where(p => (p.NombreMostrar != null && p.NombreMostrar.Contains(w))
                                                    || (p.Profesion != null && p.Profesion.Contains(w))
                                                    || (p.Especialidad != null && p.Especialidad.Contains(w))
                                                    || (p.Temas != null && p.Temas.Contains(w)));
                    }
                }

                var perfiles = consulta
                    .OrderBy(p => p.NombreMostrar)
                    .Select(p => new PerfilPublico
                    {
                        Id = p.Id,
                        IdUsuario = p.IdUsuario,
                        Slug = p.Slug,
                        NombreMostrar = p.NombreMostrar,
                        Profesion = p.Profesion,
                        Especialidad = p.Especialidad,
                        Temas = p.Temas,
                        Comuna = p.Comuna,
                        Region = p.Region,
                        Presencial = p.Presencial,
                        Online = p.Online,
                        TieneFoto = p.Foto != null
                    })
                    .ToList();

                // Promedios de una vez, y orden: mejor evaluados primero
                var ids = perfiles.Select(p => p.IdUsuario).ToList();
                var notas = db.EncuestasAtencion
                    .Where(e => ids.Contains(e.IdProfesional) && e.FechaRespuesta != null && e.Vigente == "S")
                    .GroupBy(e => e.IdProfesional)
                    .Select(g => new { Id = g.Key, Total = g.Count(), Promedio = g.Average(e => (double)(e.Calificacion ?? 0)) })
                    .ToDictionary(x => x.Id);

                foreach (var p in perfiles)
                    if (notas.TryGetValue(p.IdUsuario, out var n))
                    {
                        p.TotalOpiniones = n.Total;
                        p.PromedioCalificacion = Math.Round(n.Promedio, 1);
                    }

                var resultado = perfiles
                    .OrderByDescending(p => p.TotalOpiniones > 0)
                    .ThenByDescending(p => p.PromedioCalificacion ?? 0)
                    .ThenByDescending(p => p.TotalOpiniones)
                    .ThenBy(p => p.NombreMostrar)
                    .Skip((Math.Max(pagina, 1) - 1) * porPagina)
                    .Take(porPagina)
                    .ToList();

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos Directorio: {ex}");
                return StatusCode(500, ex);
            }
        }

        [HttpGet("Comunas")]
        public IActionResult Comunas()
        {
            try
            {
                var comunas = PerfilesVisibles()
                    .Where(p => p.Comuna != null && p.Comuna != "")
                    .Select(p => p.Comuna!)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
                return Ok(comunas);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos Comunas: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>
        /// "Añadir tu opinión" desde el perfil: crea una encuesta ligada al correo del visitante (el Site le manda el link).
        /// Un mismo correo no puede opinar dos veces del mismo profesional en 30 días; si tiene una pendiente se reutiliza.
        /// </summary>
        [HttpPost("OpinionPublica/{slug}")]
        public IActionResult OpinionPublica(string slug, SolicitudOpinionPublica solicitud)
        {
            try
            {
                PerfilPublico? perfil = PerfilVisible(slug);
                if (perfil == null) return Ok(null);

                string email = (solicitud.Email ?? string.Empty).Trim().ToLowerInvariant();
                if (email.Length > 200 || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return Ok(null);

                Usuarios? profesional = db.Usuarios.Find(perfil.IdUsuario);
                if (profesional == null) return Ok(null);

                DateTime ahora = DateTime.Now;
                DateTime desde = ahora.AddDays(-DiasEntreOpinionesPublicas);
                var previas = db.EncuestasAtencion
                    .Where(e => e.IdProfesional == perfil.IdUsuario && e.CorreoPaciente == email && e.FechaCreacion >= desde && e.Vigente == "S")
                    .OrderByDescending(e => e.Id)
                    .ToList();

                if (previas.Any(e => e.FechaRespuesta != null))
                    return Ok(new EncuestaAtencion { Token = string.Empty, Comentario = "YA_RESPONDIO" });

                EncuestaAtencion? pendiente = previas.FirstOrDefault(e => e.FechaRespuesta == null && e.FechaVencimiento > ahora);
                if (pendiente == null)
                {
                    pendiente = EncuestasAtencionController.Nueva(profesional, null, null, EncuestaAtencion.OrigenPublica);
                    pendiente.NombrePaciente = EncuestasAtencionController.Recortar(solicitud.Nombre, 200);
                    pendiente.CorreoPaciente = email;
                    db.EncuestasAtencion.Add(pendiente);
                    db.SaveChanges();
                }

                pendiente.Profesional = new Usuarios { Id = profesional.Id, Nombres = profesional.Nombres, ApellidoPaterno = profesional.ApellidoPaterno, Email = profesional.Email };
                if (profesional.IdInstitucion.HasValue) pendiente.Institucion = db.Instituciones.Find(profesional.IdInstitucion.Value);
                return Ok(pendiente);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos OpinionPublica: {ex}");
                return StatusCode(500, ex);
            }
        }

        // ---------------------------------------------------------------- Registro gratuito

        /// <summary>
        /// Crea la cuenta gratuita: una institución propia, el usuario (pendiente hasta confirmar el correo) con el perfil
        /// "Profesional gratuito" y su perfil público. Devuelve en Dato el token para el correo de confirmación.
        /// </summary>
        [HttpPost("Registrar")]
        public IActionResult Registrar(RegistroProfesional r)
        {
            try
            {
                string email = (r.Email ?? string.Empty).Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(r.Nombres) || string.IsNullOrWhiteSpace(r.ApellidoPaterno))
                    return Ok(new ResultadoApi { Mensaje = "Ingresa tu nombre y apellido." });
                if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") || email.Length > 200)
                    return Ok(new ResultadoApi { Mensaje = "Ingresa un correo válido." });
                if (string.IsNullOrWhiteSpace(r.Profesion))
                    return Ok(new ResultadoApi { Mensaje = "Ingresa tu profesión." });
                if (string.IsNullOrEmpty(r.Password) || r.Password.Length < 8)
                    return Ok(new ResultadoApi { Mensaje = "La contraseña debe tener al menos 8 caracteres." });

                Usuarios? existente = db.Usuarios.FirstOrDefault(u => (u.Usuario == email || u.Email == email) && (u.Vigente == "S" || u.Vigente == "P"));
                if (existente != null)
                {
                    if (existente.Vigente == "P")
                    {
                        // Registro sin confirmar: se reenvía el correo de confirmación
                        PerfilPublico? pendiente = db.PerfilesPublicos.FirstOrDefault(p => p.IdUsuario == existente.Id);
                        if (pendiente != null)
                        {
                            pendiente.TokenConfirmacion ??= EncuestasAtencionController.NuevoToken();
                            db.SaveChanges();
                            return Ok(new ResultadoApi { Ok = true, Id = existente.Id, Dato = pendiente.TokenConfirmacion, Mensaje = "REENVIO" });
                        }
                    }
                    return Ok(new ResultadoApi { Mensaje = "Ya existe una cuenta con ese correo. Ingresa con tu usuario o recupera tu contraseña." });
                }

                string nombreCompleto = $"{r.Nombres.Trim()} {r.ApellidoPaterno.Trim()}";
                using var tx = db.Database.BeginTransaction();

                var institucion = new Instituciones
                {
                    RazonSocial = Recortar($"Consulta {nombreCompleto}", 200),
                    Email = email,
                    Vigente = "S",
                    FechaCreacion = DateTime.Now
                };
                db.Instituciones.Add(institucion);
                db.SaveChanges();

                var usuario = new Usuarios
                {
                    Nombres = Recortar(r.Nombres, 100),
                    ApellidoPaterno = Recortar(r.ApellidoPaterno, 100),
                    ApellidoMaterno = Recortar(r.ApellidoMaterno, 100),
                    Usuario = email,
                    Email = email,
                    Password = r.Password,
                    RequiereCambioClave = "N",
                    IdPerfil = (int)EnumPerfiles.ProfesionalGratuito,
                    IdInstitucion = institucion.Id,
                    Rut = r.Rut,
                    Dv = Recortar(r.Dv, 1)?.ToUpperInvariant(),
                    Vigente = "P",
                    FechaCreacion = DateTime.Now
                };
                db.Usuarios.Add(usuario);
                db.SaveChanges();

                db.UsuarioPerfil.Add(new UsuarioPerfil
                {
                    UsuarioId = usuario.Id,
                    PerfilId = (int)EnumPerfiles.ProfesionalGratuito,
                    Vigente = "S",
                    FechaCreacion = DateTime.Now
                });

                var perfil = new PerfilPublico
                {
                    IdUsuario = usuario.Id,
                    Slug = SlugDisponible(nombreCompleto, null),
                    NombreMostrar = nombreCompleto,
                    Profesion = Recortar(r.Profesion, 100),
                    Especialidad = Recortar(r.Especialidad, 200),
                    Region = Recortar(r.Region, 100),
                    Comuna = Recortar(r.Comuna, 100),
                    Telefono = Recortar(r.Telefono, 30),
                    EmailContacto = email,
                    Prestaciones = "[]",
                    Publicado = true,
                    TokenConfirmacion = EncuestasAtencionController.NuevoToken(),
                    Vigente = "S",
                    FechaCreacion = DateTime.Now
                };
                db.PerfilesPublicos.Add(perfil);
                db.SaveChanges();
                tx.Commit();

                return Ok(new ResultadoApi { Ok = true, Id = usuario.Id, Dato = perfil.TokenConfirmacion });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos Registrar: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Confirma el correo del registro gratuito: activa la cuenta (y con ella el perfil público).</summary>
        [HttpPost("Confirmar/{token}")]
        public IActionResult Confirmar(string token)
        {
            try
            {
                PerfilPublico? perfil = db.PerfilesPublicos.FirstOrDefault(p => p.TokenConfirmacion == token);
                if (perfil == null) return Ok(new ResultadoApi { Mensaje = "El link no es válido o la cuenta ya fue confirmada." });

                Usuarios? usuario = db.Usuarios.Find(perfil.IdUsuario);
                if (usuario == null) return Ok(new ResultadoApi { Mensaje = "El link no es válido." });

                usuario.Vigente = "S";
                perfil.TokenConfirmacion = null;
                db.SaveChanges();
                return Ok(new ResultadoApi { Ok = true, Id = usuario.Id, Dato = usuario.Usuario });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos Confirmar: {ex}");
                return StatusCode(500, ex);
            }
        }

        // ---------------------------------------------------------------- Administración (SuperAdmin, lo valida el Site)

        [HttpGet("Gratuitos")]
        public IActionResult Gratuitos()
        {
            try
            {
                var idsGratuitos = db.UsuarioPerfil
                    .Where(up => up.PerfilId == (int)EnumPerfiles.ProfesionalGratuito && up.Vigente == "S")
                    .Select(up => up.UsuarioId)
                    .ToList();

                var usuarios = db.Usuarios.Where(u => idsGratuitos.Contains(u.Id) && (u.Vigente == "S" || u.Vigente == "P")).ToList();
                var perfiles = db.PerfilesPublicos.Where(p => idsGratuitos.Contains(p.IdUsuario)).ToDictionary(p => p.IdUsuario);
                var notas = db.EncuestasAtencion
                    .Where(e => idsGratuitos.Contains(e.IdProfesional) && e.FechaRespuesta != null && e.Vigente == "S")
                    .GroupBy(e => e.IdProfesional)
                    .Select(g => new { Id = g.Key, Total = g.Count(), Promedio = g.Average(e => (double)(e.Calificacion ?? 0)) })
                    .ToDictionary(x => x.Id);

                var lista = usuarios.Select(u =>
                {
                    perfiles.TryGetValue(u.Id, out var p);
                    notas.TryGetValue(u.Id, out var n);
                    return new ProfesionalGratuitoItem
                    {
                        IdUsuario = u.Id,
                        Nombre = NombreCompleto(u),
                        Rut = u.Rut.HasValue ? $"{u.Rut}-{u.Dv}" : null,
                        Email = u.Email,
                        Telefono = p?.Telefono,
                        Profesion = p?.Profesion,
                        Especialidad = p?.Especialidad,
                        Region = p?.Region,
                        Comuna = p?.Comuna,
                        Slug = p?.Slug,
                        FechaRegistro = u.FechaCreacion,
                        CorreoConfirmado = u.Vigente == "S",
                        FechaSolicitudPlanCompleto = p?.FechaSolicitudPlanCompleto,
                        TotalOpiniones = n?.Total ?? 0,
                        Promedio = n == null ? null : Math.Round(n.Promedio, 1)
                    };
                })
                .OrderByDescending(x => x.FechaSolicitudPlanCompleto.HasValue)
                .ThenByDescending(x => x.FechaRegistro)
                .ToList();

                return Ok(lista);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos Gratuitos: {ex}");
                return StatusCode(500, ex);
            }
        }

        /// <summary>Pasa un profesional gratuito a cuenta completa: perfil Especialista en lugar de Profesional gratuito.</summary>
        [HttpPost("Activar/{usuarioId}")]
        public IActionResult Activar(int usuarioId)
        {
            try
            {
                Usuarios? usuario = db.Usuarios.Find(usuarioId);
                if (usuario == null) return Ok(new ResultadoApi { Mensaje = "No se encontró el usuario." });

                foreach (var up in db.UsuarioPerfil.Where(x => x.UsuarioId == usuarioId).ToList())
                {
                    if (up.PerfilId == (int)EnumPerfiles.ProfesionalGratuito) up.Vigente = "N";
                    if (up.PerfilId == (int)EnumPerfiles.Especialista) up.Vigente = "S";
                }
                if (!db.UsuarioPerfil.Any(x => x.UsuarioId == usuarioId && x.PerfilId == (int)EnumPerfiles.Especialista))
                    db.UsuarioPerfil.Add(new UsuarioPerfil { UsuarioId = usuarioId, PerfilId = (int)EnumPerfiles.Especialista, Vigente = "S", FechaCreacion = DateTime.Now });

                usuario.IdPerfil = (int)EnumPerfiles.Especialista;
                usuario.Vigente = "S";

                var perfil = db.PerfilesPublicos.FirstOrDefault(p => p.IdUsuario == usuarioId);
                if (perfil != null) perfil.TokenConfirmacion = null;

                db.SaveChanges();
                return Ok(new ResultadoApi { Ok = true, Mensaje = $"{NombreCompleto(usuario)} ahora tiene la cuenta completa." });
            }
            catch (Exception ex)
            {
                Logger.Log($"Error PerfilesPublicos Activar: {ex}");
                return StatusCode(500, ex);
            }
        }

        // ---------------------------------------------------------------- Auxiliares

        private IQueryable<PerfilPublico> PerfilesVisibles()
        {
            var usuariosActivos = db.Usuarios.Where(u => u.Vigente == "S").Select(u => u.Id);
            return db.PerfilesPublicos.Where(p => p.Publicado && p.Vigente == "S" && usuariosActivos.Contains(p.IdUsuario));
        }

        private PerfilPublico? PerfilVisible(string slug)
        {
            slug = NormalizarSlug(slug);
            return PerfilesVisibles().FirstOrDefault(p => p.Slug == slug);
        }

        private IQueryable<EncuestaAtencion> OpinionesVisibles(int idProfesional) =>
            db.EncuestasAtencion.Where(e => e.IdProfesional == idProfesional && e.FechaRespuesta != null && e.Calificacion != null && e.Vigente == "S");

        private bool EsGratuito(int usuarioId) =>
            !db.UsuarioPerfil.Any(up => up.UsuarioId == usuarioId && up.Vigente == "S" && up.PerfilId != (int)EnumPerfiles.ProfesionalGratuito)
            && db.UsuarioPerfil.Any(up => up.UsuarioId == usuarioId && up.Vigente == "S" && up.PerfilId == (int)EnumPerfiles.ProfesionalGratuito);

        private static PerfilPublico SinDatosInternos(PerfilPublico p)
        {
            p.TieneFoto = p.Foto != null;
            p.Foto = null;
            p.TokenConfirmacion = null;
            return p;
        }

        private string SlugDisponible(string nombre, int? idPerfil)
        {
            string baseSlug = NormalizarSlug(nombre);
            if (baseSlug.Length < 3) baseSlug = "profesional";
            string slug = baseSlug;
            for (int i = 2; db.PerfilesPublicos.Any(p => p.Slug == slug && p.Id != idPerfil); i++)
                slug = $"{baseSlug}-{i}";
            return slug;
        }

        public static string NormalizarSlug(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string sinTildes = new string(texto.Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
            string slug = Regex.Replace(sinTildes.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return slug.Length > 80 ? slug[..80].Trim('-') : slug;
        }

        /// <summary>"María José Pérez" → "María José P."</summary>
        private static string NombreCorto(string? nombre)
        {
            var partes = (nombre ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0) return "Paciente";
            if (partes.Length == 1) return partes[0];
            return $"{string.Join(" ", partes.Take(partes.Length - 1))} {char.ToUpper(partes[^1][0])}.";
        }

        private static string NombreCompleto(Usuarios u) => $"{u.Nombres} {u.ApellidoPaterno}".Trim();

        private static string? Recortar(string? texto, int largo) => EncuestasAtencionController.Recortar(texto, largo);
    }
}
