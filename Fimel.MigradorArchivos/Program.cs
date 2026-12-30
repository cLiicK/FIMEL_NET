// Migra los archivos de exámenes guardados en Base64 en la BD (ExamenesPaciente.ContenidoArchivo) a Cloudflare R2.
//
// Paso 1 (copiar):   sube cada archivo, verifica el tamaño en R2 y guarda RutaArchivo + TamanoBytes.
//                    El Base64 queda en la BD, así que se puede volver atrás; el Site ya los sirve desde R2.
// Paso 2 (liberar):  con --liberar-bd, borra el Base64 de los exámenes cuyo archivo ya está en R2 con el tamaño correcto.
//
// Sin --ejecutar solo muestra lo que haría. En producción: respaldar la BD antes de cada paso.
//
// Uso:
//   dotnet run --project Fimel.MigradorArchivos -- --conexion "<connection string>" --secrets "Fimel.Site/appsettings.Secrets.json" [--ejecutar] [--liberar-bd] [--max N]
//
// --secrets apunta al appsettings.Secrets.json con la sección AlmacenamientoArchivos del MISMO entorno que --conexion
// (bucket de testing con la BD de testing; bucket de producción con la BD de producción).

using Fimel.Models;
using Fimel.Utils.Almacenamiento;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

string? Arg(string nombre)
{
    int i = Array.IndexOf(args, nombre);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}
bool Flag(string nombre) => args.Contains(nombre);

string? conexion = Arg("--conexion");
string? rutaSecrets = Arg("--secrets");
bool ejecutar = Flag("--ejecutar");
bool liberar = Flag("--liberar-bd");
int max = int.TryParse(Arg("--max"), out var m) && m > 0 ? m : int.MaxValue;

if (string.IsNullOrWhiteSpace(conexion) || string.IsNullOrWhiteSpace(rutaSecrets))
{
    Console.WriteLine("Faltan --conexion y/o --secrets. Ver el encabezado de Program.cs.");
    return 1;
}

var config = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(rutaSecrets), optional: false).Build();
var almacenamiento = AlmacenamientoArchivos.Crear(config);
if (!almacenamiento.Disponible)
{
    Console.WriteLine($"La sección AlmacenamientoArchivos de {rutaSecrets} no tiene R2 configurado completo (Proveedor R2, Endpoint, llaves y Bucket).");
    return 1;
}
string bucket = config["AlmacenamientoArchivos:R2:Bucket"] ?? "";
var csb = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(conexion);

Console.WriteLine($"BD: {csb.InitialCatalog} en {csb.DataSource}");
Console.WriteLine($"Bucket R2: {bucket}");
Console.WriteLine(ejecutar ? (liberar ? "Modo: LIBERAR BD (borra el Base64 ya copiado a R2)" : "Modo: COPIAR a R2") : "Modo: simulación (agregar --ejecutar para aplicar)");
Console.WriteLine();

var opciones = new DbContextOptionsBuilder<FimelDbContext>().UseSqlServer(conexion, o => o.CommandTimeout(300)).Options;

int ok = 0, errores = 0;

if (!liberar)
{
    List<int> ids;
    using (var db = new FimelDbContext(opciones))
        ids = db.ExamenesPaciente.Where(e => e.ContenidoArchivo != null && e.RutaArchivo == null)
                                 .OrderBy(e => e.Id).Select(e => e.Id).Take(max).ToList();
    Console.WriteLine($"Exámenes con archivo en la BD y sin copiar a R2: {ids.Count}");

    foreach (int id in ids)
    {
        using var db = new FimelDbContext(opciones);
        var examen = db.ExamenesPaciente.Single(e => e.Id == id);
        try
        {
            byte[] bytes = DecodificarBase64(examen.ContenidoArchivo!);
            string clave = AlmacenamientoArchivos.ClaveExamen(examen.IdPaciente, examen.NombreArchivo);
            Console.Write($"  #{id} paciente {examen.IdPaciente} '{examen.NombreArchivo}' {bytes.Length / 1024} KB → {clave} ... ");
            if (!ejecutar) { Console.WriteLine("(simulación)"); ok++; continue; }

            await almacenamiento.SubirAsync(clave, bytes, examen.MimeType ?? "application/octet-stream");
            long? enR2 = await almacenamiento.TamanoAsync(clave);
            if (enR2 != bytes.Length)
                throw new Exception($"tamaño en R2 {enR2?.ToString() ?? "inexistente"} distinto de {bytes.Length}");

            examen.RutaArchivo = clave;
            examen.TamanoBytes = bytes.Length;
            db.SaveChanges();
            Console.WriteLine("OK");
            ok++;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: {ex.Message}");
            errores++;
        }
    }
}
else
{
    List<int> ids;
    using (var db = new FimelDbContext(opciones))
        ids = db.ExamenesPaciente.Where(e => e.ContenidoArchivo != null && e.RutaArchivo != null)
                                 .OrderBy(e => e.Id).Select(e => e.Id).Take(max).ToList();
    Console.WriteLine($"Exámenes ya copiados a R2 que aún tienen el Base64 en la BD: {ids.Count}");

    foreach (int id in ids)
    {
        using var db = new FimelDbContext(opciones);
        var examen = db.ExamenesPaciente.Single(e => e.Id == id);
        try
        {
            long esperado = DecodificarBase64(examen.ContenidoArchivo!).Length;
            long? enR2 = await almacenamiento.TamanoAsync(examen.RutaArchivo!);
            Console.Write($"  #{id} {examen.RutaArchivo} ... ");
            if (enR2 != esperado)
                throw new Exception($"en R2 {enR2?.ToString() ?? "no existe"} bytes, en la BD {esperado}; no se borra");
            if (!ejecutar) { Console.WriteLine("verificado (simulación)"); ok++; continue; }

            examen.ContenidoArchivo = null;
            db.SaveChanges();
            Console.WriteLine("Base64 borrado");
            ok++;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: {ex.Message}");
            errores++;
        }
    }
}

Console.WriteLine();
Console.WriteLine($"Listo: {ok} OK, {errores} con error.");
return errores == 0 ? 0 : 2;

// Acepta Base64 puro o data URL ("data:application/pdf;base64,....").
static byte[] DecodificarBase64(string contenido)
{
    int coma = contenido.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? contenido.IndexOf(',') : -1;
    return Convert.FromBase64String(coma >= 0 ? contenido[(coma + 1)..] : contenido);
}
