using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Fimel.Models;
using Fimel.Models.Integraciones;
using iText.Html2pdf;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static iText.StyledXmlParser.Jsoup.Select.Evaluator;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace Fimel.Utils
{
    public class Utileria
    {
        // appsettings.Secrets.json (opcional, no va a git) sobrescribe valores sensibles como SMTP_Config:Contrasena.
        // Se busca junto a la app publicada (servidor) y en la carpeta del proyecto (local: Fimel.Site\appsettings.Secrets.json,
        // que no se copia a bin). appsettings.{Entorno}.json se aplica igual que en los controllers, para que API_URL
        // apunte a la API del entorno publicado (antes se leía solo el appsettings.json base).
        private static IConfiguration config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .AddJsonFile("appsettings.Secrets.json", optional: true)
            .AddJsonFile(new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Directory.GetCurrentDirectory()),
                "appsettings.Secrets.json", optional: true, reloadOnChange: false)
            .Build();
        private static readonly APIClient APIBase = new APIClient(config["API_URL"]);
        public static readonly string SeparadorMiles = "#,##0";

        public Usuarios ObtenerSesion(string userJson)
        {
            try
            {
                Usuarios usuarioConectado = null;

                if (!string.IsNullOrEmpty(userJson))
                { usuarioConectado = System.Text.Json.JsonSerializer.Deserialize<Usuarios>(userJson); }

                return usuarioConectado;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al Obtener Usuario en Sesion: {ex}");
                return null;
            }
        }
        public T ObtenerData<T>(string json)
        {
            var obj = JsonConvert.DeserializeObject<T>(json);
            return obj;
        }
        public byte[] HtmlToPDF(string pathHtmlSource)
        {
            try
            {
                byte[] pdfBytes;

                string baseDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Documentos", "Recetas");
                Directory.CreateDirectory(baseDirectory);

                string pathPdfDest = Path.Combine(baseDirectory, $"{DateTime.Now.Ticks}.pdf");

                using (FileStream htmlSource = File.Open(pathHtmlSource, FileMode.Open))
                using (FileStream pdfDest = File.Open(pathPdfDest, FileMode.OpenOrCreate))
                {
                    ConverterProperties converterProperties = new ConverterProperties();
                    HtmlConverter.ConvertToPdf(htmlSource, pdfDest, converterProperties);
                    pdfBytes = System.IO.File.ReadAllBytes(pathPdfDest);
                    EliminarArchivo(pathPdfDest);
                }
                return pdfBytes;
            }
            catch (Exception ex)
            {
                Logger.Log($"Error metodo HtmlToPDF (Utileria): {ex}");
                throw ex;
            }
        }

        public byte[] HtmlToPdfDesdeContenido(string htmlContent)
        {
            try
            {
                using var pdfDest = new MemoryStream();
                ConverterProperties converterProperties = new ConverterProperties();
                HtmlConverter.ConvertToPdf(htmlContent, pdfDest, converterProperties);
                return pdfDest.ToArray();
            }
            catch (Exception ex)
            {
                Logger.Log($"Error metodo HtmlToPdfDesdeContenido (Utileria): {ex}");
                throw;
            }
        }


        /// <summary>
        /// Agrega el encabezado Reply-To: el correo sigue saliendo desde la casilla de Fimel,
        /// pero al presionar "Responder" la respuesta le llega a esta dirección (p.ej. el profesional).
        /// </summary>
        private static void AgregarResponderA(MailMessage mail, string? responderA)
        {
            if (string.IsNullOrWhiteSpace(responderA)) return;
            try { mail.ReplyToList.Add(new MailAddress(responderA.Trim())); }
            catch (FormatException) { Logger.Log($"Reply-To inválido, se omite: {responderA}"); }
        }

        /// <summary>
        /// Cliente SMTP según SMTP_Config. El remitente (From) es siempre SMTP_Config:Correo, pero el login puede ser
        /// otro (SMTP_Config:Usuario), como en relays tipo Brevo (usuario xxx@smtp-brevo.com + SMTP key).
        ///   Domain     servidor SMTP (p.ej. smtp-relay.brevo.com)
        ///   Port       puerto (587 en Brevo)
        ///   Usuario    login SMTP; si va vacío se usa Correo
        ///   Contrasena contraseña / SMTP key (solo en appsettings.Secrets.json)
        ///   EnableSsl  true para STARTTLS (Brevo 587); por defecto false
        ///   TimeoutMs  tope por envío; por defecto 20000. Evita que un servidor colgado deje esperando al request.
        /// </summary>
        private static SmtpClient CrearClienteSmtp()
        {
            string usuario = config["SMTP_Config:Usuario"];
            if (string.IsNullOrWhiteSpace(usuario)) usuario = config["SMTP_Config:Correo"];
            if (string.IsNullOrWhiteSpace(config["SMTP_Config:Contrasena"]))
                Logger.Log("SMTP_Config:Contrasena está vacía: falta en appsettings.Secrets.json del Site. El servidor rechazará el envío ('Relay is not allowed').");

            return new SmtpClient(config["SMTP_Config:Domain"], Convert.ToInt32(config["SMTP_Config:Port"]))
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new System.Net.NetworkCredential(usuario, config["SMTP_Config:Contrasena"]),
                EnableSsl = bool.TryParse(config["SMTP_Config:EnableSsl"], out bool ssl) && ssl,
                Timeout = int.TryParse(config["SMTP_Config:TimeoutMs"], out int timeout) && timeout > 0 ? timeout : 20000
            };
        }

        /// <summary>
        /// Envía el correo en segundo plano: el request (guardar/modificar/anular una cita, etc.) responde de inmediato
        /// y no depende de que el servidor SMTP conteste. Los errores quedan en el log.
        /// </summary>
        public void EnviarCorreoEnSegundoPlano(EnvioCorreo correo, List<(string Path, string ContentId, string Mime)> inlineImages, string remitente,
            List<(byte[] Bytes, string FileName, string Mime)>? adjuntos = null)
        {
            Task.Run(() =>
            {
                try { EnviarCorreo(correo, inlineImages, remitente, adjuntos); }
                catch (Exception ex) { Logger.Log($"Error al EnviarCorreo (segundo plano): {ex}"); }
            });
        }

        public void EnviarCorreo(EnvioCorreo correo)
        {
            try
            {
                string destBitacora = string.Empty;
                string CCBitacora = string.Empty;
                string CCOBitacora = string.Empty;

                using var smtpClient = CrearClienteSmtp();

                using var mail = new MailMessage
                {
                    From = new MailAddress(config["SMTP_Config:Correo"], config["SMTP_Config:Display_Name"]),
                    Subject = correo.Asunto,
                    IsBodyHtml = true,
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8,
                    Body = correo.CuerpoCorreo ?? string.Empty
                };

                AgregarResponderA(mail, correo.ResponderA);

                // To
                if (correo.Destinatarios != null)
                {
                    foreach (var destinatario in correo.Destinatarios)
                    {
                        mail.To.Add(new MailAddress(destinatario));
                        destBitacora = string.Concat(destBitacora, ",", destinatario);
                    }
                }

                // CC
                if (correo.CC != null)
                {
                    foreach (var cc in correo.CC)
                    {
                        mail.CC.Add(new MailAddress(cc));
                        CCBitacora = string.Concat(CCBitacora, ",", cc);
                    }
                }

                // Bcc (CCO)
                if (correo.CCO != null)
                {
                    foreach (var cco in correo.CCO)
                    {
                        mail.Bcc.Add(new MailAddress(cco));
                        CCOBitacora = string.Concat(CCOBitacora, ",", cco);
                    }
                }

                // Envío
                smtpClient.Send(mail);

                // Bitácora
                var bitacora = new BitacoraMensajerias
                {
                    Destinatarios = destBitacora,
                    CC = CCBitacora,
                    CCO = CCOBitacora,
                    Asunto = correo.Asunto,
                    CuerpoCorreo = correo.CuerpoCorreo,
                    Vigente = "S",
                    FechaCreacion = DateTime.Now
                };

                var postBitacora = APIBase.Post<BitacoraMensajerias>("BitacoraMensajerias", bitacora);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al EnviarCorreo: {ex}");
            }
        }

        public void EnviarCorreo(EnvioCorreo correo, List<(string Path, string ContentId, string Mime)> inlineImages, string remitente,
            List<(byte[] Bytes, string FileName, string Mime)>? adjuntos = null)
        {
            try
            {
                using var smtpClient = CrearClienteSmtp();

                // El nombre visible es siempre el genérico de la casilla ("FIMEL (No responder)"): antes se
                // mostraba el del profesional/institución y los pacientes creían que le escribían a él.
                // Las respuestas igual le llegan al profesional vía Reply-To (correo.ResponderA).
                remitente = config["SMTP_Config:Display_Name"];

                using var mail = new MailMessage
                {
                    From = new MailAddress(config["SMTP_Config:Correo"], remitente),
                    Subject = correo.Asunto,
                    IsBodyHtml = true,
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8
                };

                AgregarResponderA(mail, correo.ResponderA);

                // To
                if (correo.Destinatarios != null)
                    foreach (var destinatario in correo.Destinatarios)
                        mail.To.Add(new MailAddress(destinatario));

                // CC
                if (correo.CC != null)
                    foreach (var cc in correo.CC)
                        mail.CC.Add(new MailAddress(cc));

                // Bcc
                if (correo.CCO != null)
                    foreach (var cco in correo.CCO)
                        mail.Bcc.Add(new MailAddress(cco));

                // Cuerpo
                if (inlineImages == null || inlineImages.Count == 0)
                {
                    // Envío normal
                    mail.Body = correo.CuerpoCorreo ?? string.Empty;
                }
                else
                {
                    // Con imágenes embebidas
                    var htmlView = AlternateView.CreateAlternateViewFromString(
                        correo.CuerpoCorreo ?? string.Empty,
                        Encoding.UTF8,
                        MediaTypeNames.Text.Html
                    );

                    foreach (var img in inlineImages)
                    {
                        var lr = new LinkedResource(img.Path, img.Mime)
                        {
                            ContentId = img.ContentId,
                            TransferEncoding = TransferEncoding.Base64
                        };
                        htmlView.LinkedResources.Add(lr);
                    }

                    mail.AlternateViews.Add(htmlView);
                }

                // Adjuntos (ej: PDF de receta/orden de exámenes)
                if (adjuntos != null)
                {
                    foreach (var adj in adjuntos)
                    {
                        var attachmentStream = new MemoryStream(adj.Bytes);
                        mail.Attachments.Add(new Attachment(attachmentStream, adj.FileName, adj.Mime));
                    }
                }

                smtpClient.Send(mail);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al EnviarCorreo: {ex}");
            }
        }

        public static DateTime CalcularProximaFechaRecordatorio(DateTime fechaBase, string? repetirCada)
        {
            return repetirCada switch
            {
                "Semana" => fechaBase.AddDays(7),
                "Mensual" => fechaBase.AddMonths(1),
                "Trimestral" => fechaBase.AddMonths(3),
                "Anual" => fechaBase.AddYears(1),
                "3Anios" => fechaBase.AddYears(3),
                "5Anios" => fechaBase.AddYears(5),
                _ => fechaBase.AddMonths(1)
            };
        }

        public void EliminarArchivo(string rutaArchivo)
        {
            try
            {
                File.Delete(rutaArchivo);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al intentar eliminar archivo: {ex}");
            }
        }
        public string FormatearRut(int rut, string dv)
        {
            string rutFormateado = rut.ToString("D7");
            rutFormateado = string.Format("{0:#,0}", long.Parse(rutFormateado));

            return rutFormateado + "-" + dv;
        }
        public static string FormatearRutSinDv(int rut)
        {
            string text = DigitoVerificador(rut);
            return rut.ToString(SeparadorMiles).Replace(",", ".") + "-" + text;
        }
        public static string DigitoVerificador(int rut)
        {
            double num = rut;
            double num2 = 0.0;
            double num3 = 1.0;
            while (num != 0.0)
            {
                num3 = (num3 + num % 10.0 * (9.0 - num2++ % 6.0)) % 11.0;
                num = Math.Floor(num / 10.0);
            }

            return (num3 != 0.0) ? (num3 - 1.0).ToString() : "K";
        }
        public int CalcularEdad(DateTime fechaNacimiento)
        {
            var today = DateTime.Today;

            var age = today.Year - fechaNacimiento.Year;

            if (fechaNacimiento.Date > today.AddYears(-age)) age--;

            return age;
        }
        public static string Encrypt(string plainText)
        {
            try
            {
                string key = "jdsg432387#";
                byte[] EncryptKey = { };
                byte[] IV = { 55, 34, 87, 64, 87, 195, 54, 21 };
                EncryptKey = System.Text.Encoding.UTF8.GetBytes(key.Substring(0, 8));
                DESCryptoServiceProvider des = new DESCryptoServiceProvider();
                byte[] inputByte = Encoding.UTF8.GetBytes(plainText);
                MemoryStream mStream = new MemoryStream();
                CryptoStream cStream = new CryptoStream(mStream, des.CreateEncryptor(EncryptKey, IV), CryptoStreamMode.Write);
                cStream.Write(inputByte, 0, inputByte.Length);
                cStream.FlushFinalBlock();
                return Convert.ToBase64String(mStream.ToArray());
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al encriptar: {ex}");
                return null;
            }
        }
        public static string Decrypt(string encryptedText)
        {
            try
            {
                string key = "jdsg432387#";
                byte[] DecryptKey = { };
                byte[] IV = { 55, 34, 87, 64, 87, 195, 54, 21 };
                byte[] inputByte = new byte[encryptedText.Length];

                DecryptKey = System.Text.Encoding.UTF8.GetBytes(key.Substring(0, 8));
                DESCryptoServiceProvider des = new DESCryptoServiceProvider();
                inputByte = Convert.FromBase64String(encryptedText);
                MemoryStream ms = new MemoryStream();
                CryptoStream cs = new CryptoStream(ms, des.CreateDecryptor(DecryptKey, IV), CryptoStreamMode.Write);
                cs.Write(inputByte, 0, inputByte.Length);
                cs.FlushFinalBlock();
                System.Text.Encoding encoding = System.Text.Encoding.UTF8;
                return encoding.GetString(ms.ToArray());
            }
            catch (Exception ex)
            {
                Logger.Log($"Error al desencriptar: {ex}");
                return null;
            }
        }
        public string DesencryptarBase64(string valor)
        {
            byte[] data = Convert.FromBase64String(valor);
            string originalValor = System.Text.Encoding.UTF8.GetString(data);

            return originalValor;
        }
        public int ConvertirDiaSemanaANumero(string dia)
        {
            var dias = new Dictionary<string, int>
    {
        { "Domingo", 0 },
        { "Lunes", 1 },
        { "Martes", 2 },
        { "Miércoles", 3 },
        { "Jueves", 4 },
        { "Viernes", 5 },
        { "Sábado", 6 }
    };

            return dias.ContainsKey(dia) ? dias[dia] : 0;
        }
    }
}
