namespace CapaEntidad
{
    /// <summary>Lo que el Asistente IA contesta a una pregunta: un texto y, si hace falta, una tabla.</summary>
    public class clsRespuestaAsistente
    {
        public string texto { get; set; }

        /// <summary>Tabla opcional. La fila 0 son los encabezados. Null si la respuesta es solo texto.</summary>
        public string[][] tabla { get; set; }

        /// <summary>True si no se pudo consultar la base de datos (para mostrar "Sin conexión").</summary>
        public bool errorConexion { get; set; }
    }
}
