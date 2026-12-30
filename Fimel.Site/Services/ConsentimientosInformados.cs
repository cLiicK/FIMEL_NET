using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Fimel.Models;

namespace Fimel.Site.Services
{
    /// <summary>
    /// Textos y armado HTML de los consentimientos informados (DIU/SIU, implante subdérmico y procedimientos estéticos).
    /// Es la única fuente de los textos: se usa para imprimir, para la página de firma con QR
    /// y para ver un consentimiento ya firmado.
    /// </summary>
    public static class ConsentimientosInformados
    {
        public class Item
        {
            public string Texto { get; init; } = "";
            public string[] Riesgos { get; init; } = Array.Empty<string>();
            public static implicit operator Item(string texto) => new() { Texto = texto };
        }

        /// <summary>Sección numerada de los consentimientos estéticos: párrafos, viñetas y párrafos de cierre.</summary>
        public class Seccion
        {
            public string Titulo { get; init; } = "";
            public string[] Parrafos { get; init; } = Array.Empty<string>();
            public string[] Vinetas { get; init; } = Array.Empty<string>();
            public string[] ParrafosFinales { get; init; } = Array.Empty<string>();
        }

        public class Tipo
        {
            public string Codigo { get; init; } = "";
            /// <summary>Grupo del combo en Nueva Consulta.</summary>
            public string Grupo { get; init; } = "Anticoncepción";
            public string Nombre { get; init; } = "";
            public string Titulo { get; init; } = "";
            public string Rol { get; init; } = "";
            public string PlaceholderDispositivo { get; init; } = "";
            /// <summary>Etiqueta del campo de texto libre en Nueva Consulta (y en el documento si hay secciones). Vacío = no se pide.</summary>
            public string EtiquetaDispositivo { get; init; } = "Dispositivo / marca";
            public bool Observaciones { get; init; }
            /// <summary>Subtítulo bajo el título (opcional).</summary>
            public string Subtitulo { get; init; } = "";
            /// <summary>Casillas a marcar (p.ej. tratamiento a realizar). Las no marcadas se imprimen vacías.</summary>
            public string[] Opciones { get; init; } = Array.Empty<string>();
            public string EtiquetaOpciones { get; init; } = "";
            /// <summary>Formato estético: identificación + secciones numeradas (en vez de "Yo ... declaro:" + puntos).</summary>
            public Seccion[] Secciones { get; init; } = Array.Empty<Seccion>();
            public string EtiquetaFirmaPaciente { get; init; } = "Firma Usuaria/o/e";
            /// <summary>Orden de las firmas: profesional, usuaria, representante.</summary>
            public string[] Firmas { get; init; } = Array.Empty<string>();
            public Item[] Items { get; init; } = Array.Empty<Item>();
        }

        /// <summary>Datos con que se llena un consentimiento.</summary>
        public class Datos
        {
            public string? Paciente { get; set; }
            public string? Rut { get; set; }
            public string? Domicilio { get; set; }
            public string? Fecha { get; set; }
            public string? Profesional { get; set; }
            public string? Dispositivo { get; set; }
            public string? Observaciones { get; set; }
            /// <summary>Opciones marcadas (de Tipo.Opciones).</summary>
            public string[] Opciones { get; set; } = Array.Empty<string>();
        }

        private const string RetirarConsentimiento = "Comprendo que puedo retirar mi consentimiento antes de iniciar el procedimiento.";
        private const string RecibiInformacion = "Declaro haber recibido información clara y suficiente sobre el procedimiento, su finalidad, beneficios esperados, limitaciones, riesgos y posibles complicaciones. Confirmo que he podido realizar todas las preguntas necesarias y que estas han sido respondidas satisfactoriamente.";
        private static readonly string[] FirmasEsteticas = { "usuaria", "profesional" };

        private const string Ley20584 = "Además, acorde a la Ley Nacional 20.584, autorizo la creación de una base de datos a partir " +
            "de información de mi historia clínica, consejería y el examen con fines académicos y de " +
            "investigación, resguardando en todo momento la confidencialidad de mi información " +
            "personal y sin menoscabo de mi atención ni menos sanción alguna.";

        public static readonly IReadOnlyList<Tipo> Tipos = new List<Tipo>
        {
            new()
            {
                Codigo = "InsercionDIU",
                Nombre = "Inserción de DIU / SIU",
                Titulo = "Consentimiento Informado para Inserción de Dispositivo Intrauterino",
                Rol = "consultante o apoderada/o/e",
                PlaceholderDispositivo = "Ej: T de Cobre, Mirena, Kyleena",
                Observaciones = true,
                Firmas = new[] { "profesional", "usuaria", "representante" },
                Items = new Item[]
                {
                    "Que el profesional {profesional} me ha explicado de forma clara, en qué consiste el procedimiento de inserción del dispositivo o sistema intrauterino ({dispositivo}).",
                    new()
                    {
                        Texto = "Dentro de sus complicaciones y riesgos, se me ha informado que:",
                        Riesgos = new[]
                        {
                            "El procedimiento de inserción puede resultar doloroso para la mayoría de las mujeres.",
                            "Existe un riesgo de expulsión que es menor al 1%, principalmente los primeros 3 meses.",
                            "Existe un riesgo de infección pélvica del 1%.",
                            "Existe un riesgo de incrustación de 1 en 10.000 usuarias.",
                            "Existe un riesgo de perforación uterina alrededor del 1,5%.",
                            "Existe igualmente, riesgo de lipotimia, acompañada de mareos y/o náuseas.",
                            "Existe la posibilidad de que el DIU/SIU descienda y tenga que ser retirado, sin opción de reutilizarlo ni ser reembolsado."
                        }
                    },
                    "El examen pélvico y/o ecográfico, no garantiza el éxito de la inserción.",
                    "Que he recibido consejería y he elegido de forma consciente e informada este método anticonceptivo.",
                    "Declaro que toda la información entregada al profesional es completa y fidedigna.",
                    "Me han sido entregadas las indicaciones y cuidados que debo tener post inserción del dispositivo o sistema intrauterino.",
                    "Consiento de manera libre y voluntaria que se me realice el procedimiento de inserción del dispositivo o sistema intrauterino.",
                    Ley20584
                }
            },
            new()
            {
                Codigo = "ExtraccionDIU",
                Nombre = "Extracción de DIU / SIU",
                Titulo = "Consentimiento Informado para Extracción de Dispositivo Intrauterino",
                Rol = "consultante o apoderada/o/e",
                PlaceholderDispositivo = "Ej: T de Cobre, Mirena, Kyleena",
                Observaciones = true,
                Firmas = new[] { "profesional", "usuaria", "representante" },
                Items = new Item[]
                {
                    "Que el profesional {profesional} me ha explicado de forma clara, en qué consiste el procedimiento de extracción del dispositivo o sistema intrauterino ({dispositivo}).",
                    "Me han sido entregadas las indicaciones y cuidados que debo tener post extracción del dispositivo o sistema intrauterino.",
                    "Consiento de manera libre y voluntaria que se me realice el procedimiento de extracción del dispositivo o sistema intrauterino.",
                    Ley20584
                }
            },
            new()
            {
                Codigo = "InsercionImplante",
                Nombre = "Inserción de implante subdérmico",
                Titulo = "Consentimiento Informado para Inserción de Implante Subdérmico",
                Rol = "paciente o apoderado",
                PlaceholderDispositivo = "Ej: Implanon NXT, Jadelle",
                Observaciones = false,
                Firmas = new[] { "usuaria", "profesional", "representante" },
                Items = new Item[]
                {
                    "Que el profesional {profesional} me ha explicado de forma clara, en qué consiste el procedimiento de inserción del implante subdérmico ({dispositivo}), sus complicaciones y riesgos.",
                    "Que he recibido consejería, resuelto dudas y he elegido de forma consciente e informada este método anticonceptivo.",
                    "Me han sido entregadas las indicaciones y cuidados que debo tener post inserción del implante.",
                    "Consiento de manera libre y voluntaria que se me realice el procedimiento de inserción del implante subdérmico.",
                    "Dentro de sus complicaciones y riesgos, se me ha informado que: existe un riesgo de que, ante una cicatrización no adecuada, puede haber escape del implante. Existe riesgo de que el implante migre a la circulación venosa, por lo cual se me ha informado debo asistir a control en un mes o antes si noto que el implante se ha desplazado de la zona de inserción. Existe la posibilidad de presentar hematoma y/o moretones en la zona intervenida durante los días posteriores al procedimiento.",
                    Ley20584,
                    "Declaro que toda la información entregada por mí, al profesional tratante es completa y fidedigna, tengo la certeza de que no estoy embarazada y que no soy alérgica al anestésico local.",
                    "Me comprometo a asistir a los controles posteriores, de la semana, del mes y luego anual. Y a consultar en caso de necesidad fuera de estos tiempos establecidos."
                }
            },
            new()
            {
                Codigo = "RetiroImplante",
                Nombre = "Retiro de implante subdérmico",
                Titulo = "Consentimiento Informado para Retiro de Implante Subdérmico",
                Rol = "consultante o apoderado",
                PlaceholderDispositivo = "Ej: Implanon NXT, Jadelle",
                Observaciones = false,
                Firmas = new[] { "usuaria", "profesional", "representante" },
                Items = new Item[]
                {
                    new()
                    {
                        Texto = "Que el profesional {profesional} me ha explicado de forma clara, en qué consiste el procedimiento de retiro del implante subdérmico ({dispositivo}), sus complicaciones y riesgos, tales como:",
                        Riesgos = new[]
                        {
                            "Que la zona intervenida presente hematoma y/o “moretones” durante los días posteriores al procedimiento.",
                            "Existe un riesgo de que pueda haber infección en la zona intervenida.",
                            "En algunos casos, puede ser necesaria una segunda incisión para el éxito del procedimiento.",
                            "En algunos casos, es posible que no se pueda extraer el/los implante/es."
                        }
                    },
                    "Al término de la consulta, se me hará la entrega de las indicaciones y cuidados que debo tener posterior al procedimiento.",
                    "Consiento de manera libre y voluntaria que se me realice el procedimiento de retiro del implante subdérmico.",
                    "Declaro que toda la información entregada al profesional es completa y fidedigna.",
                    Ley20584
                }
            },
            new()
            {
                Codigo = "Fibroblast",
                Grupo = "Estética",
                Nombre = "Fibroblast (Plasmapen)",
                Titulo = "Consentimiento Informado Procedimiento Estético de Fibroblast",
                EtiquetaDispositivo = "",
                Firmas = FirmasEsteticas,
                EtiquetaFirmaPaciente = "Firma Paciente",
                Secciones = new Seccion[]
                {
                    new()
                    {
                        Titulo = "Descripción del procedimiento",
                        Parrafos = new[]
                        {
                            "El Fibroblast es un procedimiento estético no quirúrgico que utiliza un dispositivo de tecnología Plasmapen, el cual genera un arco de plasma mediante energía eléctrica, produciendo microlesiones térmicas superficiales y controladas en la piel. Su finalidad es estimular los procesos naturales de reparación cutánea y favorecer la retracción de la piel, buscando mejorar su firmeza y apariencia.",
                            "El tratamiento puede utilizarse en zonas específicas, como párpados, contorno de ojos, rostro y otras áreas corporales, según evaluación previa y pertinencia del procedimiento."
                        }
                    },
                    new()
                    {
                        Titulo = "Alcance y resultados esperados",
                        Parrafos = new[]
                        {
                            "Declaro comprender que el procedimiento tiene una finalidad exclusivamente estética y que sus resultados son variables, dependiendo de las características individuales de la piel, edad, zona tratada y respuesta de cicatrización.",
                            "Se me ha informado que pueden requerirse varias sesiones y que los resultados no son inmediatos ni garantizados. Asimismo, comprendo que este procedimiento no reemplaza una cirugía ni garantiza resultados equivalentes a una intervención quirúrgica."
                        }
                    },
                    new()
                    {
                        Titulo = "Riesgos y posibles complicaciones",
                        Parrafos = new[] { "Se me ha informado que pueden presentarse efectos secundarios y complicaciones, entre ellos:" },
                        Vinetas = new[]
                        {
                            "Enrojecimiento, inflamación, ardor y sensibilidad en la zona tratada.",
                            "Formación de pequeñas costras y puntos de tratamiento.",
                            "Edema, especialmente en la región periocular, que puede persistir varios días.",
                            "Cambios temporales o permanentes en la pigmentación (hiperpigmentación o hipopigmentación).",
                            "Quemaduras o infección local.",
                            "Cicatrices, alteraciones de textura o irregularidades en la piel.",
                            "Cicatrización prolongada o resultados estéticos insatisfactorios."
                        },
                        ParrafosFinales = new[] { "Comprendo que el incumplimiento de los cuidados posteriores, especialmente la exposición solar, puede aumentar el riesgo de complicaciones y alteraciones pigmentarias." }
                    },
                    new()
                    {
                        Titulo = "Declaración y autorización",
                        Parrafos = new[]
                        {
                            RecibiInformacion,
                            "Declaro haber informado de manera veraz mis antecedentes de salud, alergias, medicamentos y condiciones médicas relevantes. Asimismo, me comprometo a cumplir las indicaciones y cuidados posteriores entregados por el profesional.",
                            RetirarConsentimiento,
                            "Por medio de este documento, autorizo voluntariamente la realización del procedimiento estético Fibroblast con Plasmapen, comprendiendo y aceptando las condiciones anteriormente señaladas."
                        }
                    }
                }
            },
            new()
            {
                Codigo = "LesionesPlasmapen",
                Grupo = "Estética",
                Nombre = "Extracción de lesiones cutáneas (Plasmapen)",
                Titulo = "Consentimiento Informado Procedimiento Estético de Extracción de Lesiones Cutáneas",
                EtiquetaDispositivo = "",
                Firmas = FirmasEsteticas,
                EtiquetaFirmaPaciente = "Firma Paciente",
                Secciones = new Seccion[]
                {
                    new()
                    {
                        Titulo = "Descripción del procedimiento",
                        Parrafos = new[] { "El procedimiento consiste en la aplicación de tecnología Plasmapen, dispositivo que genera un arco de plasma mediante energía eléctrica, produciendo una acción térmica superficial y controlada sobre la piel. Se utiliza con finalidad estética para tratar lesiones cutáneas como lunares, verrugas y acrocordones, buscando su eliminación o reducción." }
                    },
                    new()
                    {
                        Titulo = "Finalidad y alcance del tratamiento",
                        Parrafos = new[]
                        {
                            "Declaro estar en conocimiento de que este procedimiento se realiza exclusivamente por motivos estéticos y no con fines diagnósticos o terapéuticos.",
                            "Se deja expresa constancia de que NO se realiza biopsia ni estudio histopatológico de las lesiones tratadas. Por lo tanto, no se obtiene una muestra para determinar su naturaleza o descartar patologías cutáneas.",
                            "Comprendo que el procedimiento no garantiza la eliminación completa ni que la lesión no vuelva a aparecer."
                        }
                    },
                    new()
                    {
                        Titulo = "Riesgos y posibles complicaciones",
                        Parrafos = new[] { "Se me ha informado que, como todo procedimiento que involucra la piel, pueden presentarse efectos secundarios o complicaciones, entre ellos:" },
                        Vinetas = new[]
                        {
                            "Dolor, ardor, enrojecimiento e inflamación local.",
                            "Formación de pequeñas costras o sensibilidad en la zona tratada.",
                            "Sangrado leve o infección local.",
                            "Cambios en la pigmentación de la piel (manchas oscuras o claras).",
                            "Cicatrices o alteraciones en la textura cutánea.",
                            "Cicatrización prolongada, eliminación incompleta o reaparición de la lesión."
                        },
                        ParrafosFinales = new[] { "Comprendo que la evolución y los resultados dependen de factores individuales y del cumplimiento de los cuidados posteriores." }
                    },
                    new()
                    {
                        Titulo = "Declaración y autorización",
                        Parrafos = new[]
                        {
                            "Declaro haber recibido información clara y suficiente sobre el procedimiento, su finalidad exclusivamente estética, sus riesgos, posibles complicaciones y limitaciones. Confirmo que he podido realizar todas las preguntas necesarias y que estas han sido respondidas satisfactoriamente.",
                            "Declaro que la información entregada sobre mis antecedentes de salud, alergias y medicamentos es veraz. " + RetirarConsentimiento,
                            "Por medio de este documento, autorizo voluntariamente la realización del procedimiento estético descrito, comprendiendo y aceptando las condiciones anteriormente señaladas."
                        }
                    }
                }
            },
            new()
            {
                Codigo = "PRP",
                Grupo = "Estética",
                Nombre = "Plasma rico en plaquetas (PRP)",
                Titulo = "Consentimiento Informado Procedimiento Estético de Plasma Rico en Plaquetas (PRP)",
                EtiquetaDispositivo = "",
                Firmas = FirmasEsteticas,
                EtiquetaFirmaPaciente = "Firma Paciente",
                Secciones = new Seccion[]
                {
                    new()
                    {
                        Titulo = "Descripción del procedimiento",
                        Parrafos = new[]
                        {
                            "El Plasma Rico en Plaquetas (PRP) es un procedimiento que consiste en la extracción de una muestra de sangre del propio paciente, la cual es procesada mediante centrifugación para obtener una fracción plasmática con una concentración de plaquetas superior a la habitual.",
                            "Posteriormente, el preparado obtenido se aplica en la zona a tratar mediante la técnica indicada por el profesional, con el objetivo de aprovechar los factores de crecimiento presentes en las plaquetas y favorecer los procesos naturales de reparación y regeneración de los tejidos."
                        }
                    },
                    new()
                    {
                        Titulo = "Finalidad y resultados esperados",
                        Parrafos = new[]
                        {
                            "Declaro comprender que el procedimiento tiene una finalidad estética y que sus resultados pueden variar según las características individuales, condiciones de salud y respuesta biológica de cada paciente.",
                            "Se me ha informado que los resultados no son inmediatos ni están garantizados, pudiendo requerirse más de una sesión para obtener los efectos esperados. Comprendo que el PRP no reemplaza tratamientos médicos ni garantiza resultados específicos."
                        }
                    },
                    new()
                    {
                        Titulo = "Riesgos y posibles complicaciones",
                        Parrafos = new[] { "Se me ha informado que, aunque se utiliza sangre del propio paciente, el procedimiento no está exento de riesgos. Entre las posibles complicaciones se encuentran:" },
                        Vinetas = new[]
                        {
                            "Dolor, sensibilidad, ardor o molestias en la zona de aplicación.",
                            "Enrojecimiento, inflamación y edema transitorio.",
                            "Hematomas o pequeños sangrados en los sitios de punción.",
                            "Infección local.",
                            "Reacciones inflamatorias o sensibilidad prolongada.",
                            "Lesión de pequeños vasos sanguíneos o estructuras cercanas, dependiendo de la zona y técnica de aplicación.",
                            "Mareos, náuseas o desmayo asociado a la extracción de sangre.",
                            "Resultados estéticos variables o ausencia del efecto esperado."
                        }
                    },
                    new()
                    {
                        Titulo = "Declaración y autorización",
                        Parrafos = new[]
                        {
                            RecibiInformacion,
                            "Declaro haber informado de manera veraz mis antecedentes de salud, enfermedades, alergias, medicamentos y tratamientos actuales, especialmente aquellos que puedan afectar la coagulación o la extracción de sangre.",
                            RetirarConsentimiento,
                            "Por medio de este documento, autorizo voluntariamente la extracción de sangre, su procesamiento y la posterior aplicación del Plasma Rico en Plaquetas (PRP), comprendiendo y aceptando las condiciones anteriormente señaladas."
                        }
                    }
                }
            },
            new()
            {
                Codigo = "Bioestimulacion",
                Grupo = "Estética",
                Nombre = "Bioestimulación (Pink Glow, ADN de salmón, exosomas)",
                Titulo = "Consentimiento Informado Procedimientos Estéticos de Bioestimulación y Regeneración Cutánea",
                Subtitulo = "Pink Glow · ADN de Salmón · Exosomas",
                EtiquetaOpciones = "Tratamiento a realizar",
                Opciones = new[] { "Pink Glow", "ADN de Salmón (PDRN / Polinucleótidos)", "Exosomas" },
                EtiquetaDispositivo = "Zona de aplicación",
                PlaceholderDispositivo = "Ej: rostro, cuello, escote",
                Firmas = FirmasEsteticas,
                EtiquetaFirmaPaciente = "Firma Paciente",
                Secciones = new Seccion[]
                {
                    new()
                    {
                        Titulo = "Descripción del procedimiento",
                        Parrafos = new[] { "El procedimiento consiste en la aplicación de productos utilizados en tratamientos estéticos destinados a mejorar la apariencia, calidad, hidratación y textura de la piel." },
                        Vinetas = new[]
                        {
                            "Pink Glow: Tratamiento estético mediante la aplicación de activos destinados a favorecer la luminosidad, hidratación y apariencia uniforme de la piel.",
                            "ADN de Salmón (PDRN / Polinucleótidos): Producto que contiene derivados de polinucleótidos utilizados en tratamientos de bioestimulación y reparación cutánea.",
                            "Exosomas: Productos que contienen vesículas extracelulares o componentes derivados de procesos biotecnológicos, utilizados con fines estéticos según las características y autorización correspondiente del producto."
                        },
                        ParrafosFinales = new[] { "La aplicación podrá realizarse mediante la técnica indicada por el profesional, según el producto, la zona a tratar y la evaluación previa." }
                    },
                    new()
                    {
                        Titulo = "Finalidad y resultados esperados",
                        Parrafos = new[]
                        {
                            "Declaro comprender que estos procedimientos tienen una finalidad estética y que buscan mejorar determinados aspectos de la calidad cutánea. Los resultados son variables y dependen de las características individuales, el producto utilizado y la respuesta de cada paciente.",
                            "Se me ha informado que los resultados no son inmediatos ni están garantizados y que pueden requerirse varias sesiones. Estos tratamientos no reemplazan procedimientos médicos ni garantizan resultados específicos."
                        }
                    },
                    new()
                    {
                        Titulo = "Riesgos y posibles complicaciones",
                        Parrafos = new[] { "Se me ha informado que pueden presentarse efectos secundarios y complicaciones, entre ellos:" },
                        Vinetas = new[]
                        {
                            "Enrojecimiento, inflamación, ardor y sensibilidad local.",
                            "Dolor o molestias durante y después de la aplicación.",
                            "Hematomas, pequeños sangrados o edema.",
                            "Picazón o reacciones de hipersensibilidad al producto.",
                            "Infección en la zona de aplicación.",
                            "Formación de pequeños nódulos o irregularidades cutáneas.",
                            "Alteraciones pigmentarias o inflamación prolongada.",
                            "Resultados estéticos insatisfactorios o ausencia del efecto esperado."
                        },
                        ParrafosFinales = new[] { "Comprendo que los riesgos pueden variar dependiendo del producto utilizado, su composición, vía de administración y características individuales." }
                    },
                    new()
                    {
                        Titulo = "Declaración y autorización",
                        Parrafos = new[]
                        {
                            "Declaro haber recibido información clara y suficiente sobre el tratamiento seleccionado, sus características, finalidad, beneficios esperados, limitaciones, riesgos y posibles complicaciones.",
                            "Declaro haber informado de manera veraz mis antecedentes de salud, alergias, medicamentos, tratamientos actuales y cualquier condición médica relevante.",
                            "Confirmo que he podido realizar todas las preguntas necesarias y que estas han sido respondidas satisfactoriamente. " + RetirarConsentimiento,
                            "Por medio de este documento, autorizo voluntariamente la realización del tratamiento estético seleccionado, comprendiendo y aceptando las condiciones anteriormente señaladas."
                        }
                    }
                }
            }
        };

        public static Tipo? ObtenerTipo(string? codigo) =>
            Tipos.FirstOrDefault(t => string.Equals(t.Codigo, codigo, StringComparison.OrdinalIgnoreCase));

        private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);
        private static string E(string? texto) => Encoder.Encode(texto ?? "");

        // Valor subrayado; si viene vacío queda la línea en blanco para completarla a mano.
        private static string Campo(string? valor, string clase = "") =>
            $"<span class=\"campo {clase}\">{(string.IsNullOrWhiteSpace(valor) ? "&nbsp;" : E(valor))}</span>";

        private static string RenderTexto(string texto, Datos d) =>
            E(texto)
                .Replace(E("{profesional}"), Campo(d.Profesional, "largo"))
                .Replace(E("{dispositivo}"), Campo(d.Dispositivo));

        /// <summary>
        /// Cuerpo del documento (título, declaración, puntos y observaciones), sin encabezado ni firmas.
        /// Es lo que se guarda al crear un consentimiento para firma digital.
        /// </summary>
        public static string RenderCuerpo(Tipo tipo, Datos d)
        {
            if (tipo.Secciones.Length > 0) return RenderCuerpoSecciones(tipo, d);

            var sb = new StringBuilder();
            sb.Append($"<h1>{E(tipo.Titulo)}</h1>");
            sb.Append("<p class=\"declaracion\">");
            sb.Append($"Yo {Campo(d.Paciente, "largo")} RUT {Campo(d.Rut)} con domicilio en {Campo(d.Domicilio, "largo")} ");
            sb.Append($"como {E(tipo.Rol)}, con fecha {Campo(d.Fecha, "corto")}, declaro:");
            sb.Append("</p><ol class=\"items\">");
            foreach (Item item in tipo.Items)
            {
                sb.Append("<li>").Append(RenderTexto(item.Texto, d));
                if (item.Riesgos.Length > 0)
                {
                    sb.Append("<ul class=\"riesgos\">");
                    foreach (string r in item.Riesgos) sb.Append("<li>").Append(E(r)).Append("</li>");
                    sb.Append("</ul>");
                }
                sb.Append("</li>");
            }
            sb.Append("</ol>");

            if (tipo.Observaciones || !string.IsNullOrWhiteSpace(d.Observaciones))
            {
                sb.Append("<div class=\"observaciones\"><span class=\"lbl\">Observaciones:</span>");
                sb.Append(string.IsNullOrWhiteSpace(d.Observaciones)
                    ? "<div class=\"linea\"></div><div class=\"linea\"></div>"
                    : $"<div class=\"texto\">{E(d.Observaciones)}</div>");
                sb.Append("</div>");
            }
            return sb.ToString();
        }

        /// <summary>Formato de los consentimientos estéticos: identificación del paciente y secciones numeradas.</summary>
        private static string RenderCuerpoSecciones(Tipo tipo, Datos d)
        {
            var sb = new StringBuilder();
            sb.Append($"<h1>{E(tipo.Titulo)}</h1>");
            if (!string.IsNullOrWhiteSpace(tipo.Subtitulo))
                sb.Append($"<p class=\"subtitulo\">{E(tipo.Subtitulo)}</p>");

            sb.Append("<div class=\"identificacion\"><h2>Identificación del paciente</h2>");
            sb.Append($"<p>Nombre completo: {Campo(d.Paciente, "largo")}</p>");
            sb.Append($"<p>RUT: {Campo(d.Rut)} &nbsp; Fecha: {Campo(d.Fecha, "corto")}</p>");
            if (tipo.Opciones.Length > 0)
            {
                sb.Append($"<p class=\"lbl-opciones\">{E(tipo.EtiquetaOpciones)}:</p><ul class=\"opciones\">");
                foreach (string o in tipo.Opciones)
                {
                    bool marcada = d.Opciones.Any(x => string.Equals(x?.Trim(), o, StringComparison.OrdinalIgnoreCase));
                    sb.Append($"<li><span class=\"casilla\">{(marcada ? "X" : "&nbsp;")}</span> {E(o)}</li>");
                }
                sb.Append("</ul>");
            }
            if (!string.IsNullOrWhiteSpace(tipo.EtiquetaDispositivo))
                sb.Append($"<p>{E(tipo.EtiquetaDispositivo)}: {Campo(d.Dispositivo, "largo")}</p>");
            sb.Append("</div>");

            int n = 1;
            foreach (Seccion s in tipo.Secciones)
            {
                sb.Append($"<div class=\"seccion\"><h2>{n++}. {E(s.Titulo)}</h2>");
                foreach (string p in s.Parrafos) sb.Append($"<p>{E(p)}</p>");
                if (s.Vinetas.Length > 0)
                {
                    sb.Append("<ul class=\"riesgos\">");
                    foreach (string v in s.Vinetas) sb.Append("<li>").Append(E(v)).Append("</li>");
                    sb.Append("</ul>");
                }
                foreach (string p in s.ParrafosFinales) sb.Append($"<p>{E(p)}</p>");
                sb.Append("</div>");
            }

            if (!string.IsNullOrWhiteSpace(d.Observaciones))
                sb.Append($"<div class=\"observaciones\"><span class=\"lbl\">Observaciones:</span><div class=\"texto\">{E(d.Observaciones)}</div></div>");
            return sb.ToString();
        }

        public static string RenderEncabezado(string? logoBase64, string? institucion, string urlSitio)
        {
            string logoUrl = string.IsNullOrEmpty(logoBase64)
                ? $"{urlSitio}img/logo_fimel_correo.png"
                : $"data:image/png;base64,{logoBase64}";
            return "<div class=\"header\">" +
                   $"<div class=\"header-logo\"><img src=\"{E(logoUrl)}\" alt=\"Logo\" onerror=\"this.style.display='none'\"></div>" +
                   $"<div class=\"header-right\">{E(institucion)}</div>" +
                   "</div><div class=\"divider-salmon\"></div>";
        }

        /// <summary>Fila de firmas. Si el consentimiento está firmado digitalmente, la firma va sobre la línea que corresponde.</summary>
        public static string RenderFirmas(Tipo tipo, ConsentimientoFirma c)
        {
            bool firmado = c.Estado == "Firmado" && !string.IsNullOrEmpty(c.FirmaPaciente);
            bool firmaRepresentante = firmado && c.TipoFirmante == "Representante";
            string Img(string? b64) => string.IsNullOrEmpty(b64) ? "" : $"<img class=\"firma-img\" src=\"data:image/png;base64,{E(b64)}\" alt=\"Firma\">";

            string titulo = c.TituloProfesional ?? "";
            string etiquetaProfesional = string.IsNullOrWhiteSpace(titulo) || titulo.Contains("matr", StringComparison.OrdinalIgnoreCase)
                ? "Matrona/ón" : titulo;

            // Si firmó un representante legal en un documento que no trae su línea, se agrega igual.
            IEnumerable<string> firmas = firmaRepresentante && !tipo.Firmas.Contains("representante")
                ? tipo.Firmas.Append("representante")
                : tipo.Firmas;

            var sb = new StringBuilder("<table class=\"firmas\"><tr>");
            foreach (string f in firmas)
            {
                switch (f)
                {
                    case "profesional":
                        sb.Append($"<td><div class=\"firma-espacio\">{Img(c.FirmaProfesional)}</div>" +
                                  $"<div class=\"firma-linea\">Firma {E(etiquetaProfesional)}</div>" +
                                  $"<div class=\"firma-detalle\">{E(c.NombreProfesional)}</div>" +
                                  $"<div class=\"firma-detalle\">{E(c.RutProfesional)}</div></td>");
                        break;
                    case "usuaria":
                        sb.Append($"<td><div class=\"firma-espacio\">{(firmado && !firmaRepresentante ? Img(c.FirmaPaciente) : "")}</div>" +
                                  $"<div class=\"firma-linea\">{E(tipo.EtiquetaFirmaPaciente)}</div>" +
                                  $"<div class=\"firma-detalle\">{E(c.NombrePaciente)}</div>" +
                                  $"<div class=\"firma-detalle\">{E(c.RutPaciente)}</div></td>");
                        break;
                    case "representante":
                        sb.Append($"<td><div class=\"firma-espacio\">{(firmaRepresentante ? Img(c.FirmaPaciente) : "")}</div>" +
                                  "<div class=\"firma-linea\">Firma Representante Legal</div>" +
                                  (firmaRepresentante
                                      ? $"<div class=\"firma-detalle\">{E(c.NombreFirmante)}</div><div class=\"firma-detalle\">{E(c.RutFirmante)}</div>"
                                      : "<div class=\"firma-rut-blanco\">Nombre:</div><div class=\"firma-rut-blanco\">RUT:</div>") +
                                  "</td>");
                        break;
                }
            }
            sb.Append("</tr></table>");
            return sb.ToString();
        }

        /// <summary>Cajita con la evidencia de la firma electrónica.</summary>
        public static string RenderEvidencia(ConsentimientoFirma c)
        {
            if (c.Estado != "Firmado") return "";
            string fecha = c.FechaFirma?.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture) ?? "";
            string firmante = c.TipoFirmante == "Representante" ? "Representante legal" : "Paciente";
            string hash = c.HashDocumento ?? "";
            string hashCorto = hash.Length >= 16
                ? string.Join("-", Enumerable.Range(0, 4).Select(i => hash.Substring(i * 4, 4)))
                : hash;

            return "<div class=\"evidencia\">" +
                   "<div class=\"evidencia-titulo\">Firmado electrónicamente</div>" +
                   "<table>" +
                   $"<tr><td class=\"lbl\">Firmado por</td><td>{E(c.NombreFirmante)}{(string.IsNullOrWhiteSpace(c.RutFirmante) ? "" : " · RUT " + E(c.RutFirmante))} ({firmante})</td></tr>" +
                   $"<tr><td class=\"lbl\">Fecha y hora</td><td>{E(fecha)} (registrada por el servidor) · IP {E(c.IpFirma)}</td></tr>" +
                   $"<tr><td class=\"lbl\">Dispositivo</td><td class=\"ua\">{E(c.UserAgentFirma)}</td></tr>" +
                   $"<tr><td class=\"lbl\">Código de verificación</td><td><b>{E(hashCorto)}</b><div class=\"hash\">SHA-256: {E(hash)}</div></td></tr>" +
                   "</table></div>";
        }

        /// <summary>Página HTML completa del consentimiento (para imprimir o ver).</summary>
        public static string RenderPagina(Tipo tipo, ConsentimientoFirma c, string? logoBase64, string urlSitio, bool imprimirAlCargar)
        {
            string script = imprimirAlCargar
                ? "<script>window.onafterprint=function(){window.close();};window.onload=function(){window.print();};</script>"
                : "";
            string barra = imprimirAlCargar
                ? ""
                : "<div class=\"barra no-print\"><button onclick=\"window.print()\">Imprimir</button></div>";

            return "<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\">" +
                   "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
                   $"<title>{E(tipo.Titulo)}</title>" +
                   $"<link rel=\"stylesheet\" href=\"{E(urlSitio)}css/consentimiento.css?v=4\">" +
                   "</head><body" + (c.Estado == "Firmado" ? " class=\"firmado\"" : "") + ">" + barra + "<div class=\"page\">" +
                   RenderEncabezado(logoBase64, c.NombreInstitucion, urlSitio) +
                   (c.HtmlCuerpo ?? "") +
                   RenderFirmas(tipo, c) +
                   RenderEvidencia(c) +
                   "<div class=\"powered\">FIMEL · Sistema de Gestión Médica</div>" +
                   "</div>" + script + "</body></html>";
        }
    }
}
