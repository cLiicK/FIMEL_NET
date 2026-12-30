namespace Fimel.Models
{
    public class Modulos : LayerSuperType
    {
        public string Nombre { get; set; } = string.Empty;
        public string Controller { get; set; } = string.Empty;
        public string Accion { get; set; } = string.Empty;
        public int Orden { get; set; }

        /// <summary>
        /// Grupo del menú al que pertenece (otra fila de Modulos). Un grupo es una fila sin Controller/Accion;
        /// el menú lateral lo muestra como submenú plegable con los módulos que apuntan a él.
        /// </summary>
        public int? IdPadre { get; set; }
    }
}
