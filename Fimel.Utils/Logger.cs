using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Fimel.Utils
{
    public class Logger
    {
        // Se superpone appsettings.{Entorno}.json igual que en el resto de la app: el appsettings.json base trae una
        // RutaLogs de desarrollo (D:\Proyectos\...) que en el servidor no existe.
        private static IConfiguration config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .Build();
        private static string _bandejaLogs = string.IsNullOrWhiteSpace(config["RutaLogs"]) ? "Logs" : config["RutaLogs"]!;
        private static readonly object _lock = new object();

        private static string Fecha => $"{DateTime.Now.Year}{DateTime.Now.Month.ToString().PadLeft(2, '0')}{DateTime.Now.Day.ToString().PadLeft(2, '0')}";

        private static string Formatear(string texto)
        {
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.AppendLine("<strong>" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "</strong><br/>");
            stringBuilder.AppendLine("     " + texto);
            stringBuilder.AppendLine("<br/><br/>");
            return stringBuilder.ToString();
        }

        /// <summary>
        /// Escribe en la bandeja de logs. Nunca lanza excepción: se llama desde bloques catch que deben
        /// "registrar y seguir" (p.ej. un correo que falla no puede botar el guardado de una cita).
        /// Si RutaLogs no es accesible, cae a la carpeta Logs junto a la app.
        /// </summary>
        private static void Escribir(string nombreArchivo, string contenido)
        {
            lock (_lock)
            {
                foreach (var carpeta in new[] { _bandejaLogs, Path.Combine(AppContext.BaseDirectory, "Logs") })
                {
                    try
                    {
                        Directory.CreateDirectory(carpeta);
                        File.AppendAllText(Path.Combine(carpeta, nombreArchivo), contenido);
                        return;
                    }
                    catch
                    {
                        // probar la siguiente carpeta
                    }
                }
            }
        }

        public static void Log(string texto) => Escribir($"{Fecha}.log", Formatear(texto));

        public static void Log(string filePrefix, string texto) => Escribir($"{filePrefix}_{Fecha}.log", Formatear(texto));

        public static void LogRuteo(string texto) => Escribir($"seguimiento_{Fecha}.log", Formatear(texto));

        public static void LogLiteral(string texto) => Escribir($"reg_{Fecha}.log", texto + Environment.NewLine);
    }
}
