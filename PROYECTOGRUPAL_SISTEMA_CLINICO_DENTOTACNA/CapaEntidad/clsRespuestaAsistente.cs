namespace CapaEntidad
{
    // lo que el asistente contesta a una pregunta
    public class clsRespuestaAsistente
    {
        // texto de la respuesta que se muestra en la burbuja del chat
        public string texto { get; set; }

        // tabla opcional (la fila 0 son los encabezados); null si la respuesta es solo texto
        public string[][] tabla { get; set; }

        // true si no se pudo consultar la base de datos (el formulario muestra "Sin conexión")
        public bool errorConexion { get; set; }

        // true si respondió la IA (Claude); false si respondió el modo de palabras clave
        public bool usoIA { get; set; }

        // motivo por el que no se pudo usar la IA (sin internet, API key inválida...); null si no hubo problema
        public string avisoIA { get; set; }
    }
}
