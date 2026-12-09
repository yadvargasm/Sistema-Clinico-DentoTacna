namespace CapaEntidad
{
    // pregunta del cuestionario de antecedentes (alergias, enfermedades...)
    public class clsPreguntaAnamnesis
    {
        public int idPregunta { get; set; }
        public string pregunta { get; set; }
        public string textoAlerta { get; set; }
        public bool requiereDetalle { get; set; }
        public string textoAyuda { get; set; }
    }

    // respuesta del paciente a una pregunta: si/no y el detalle
    public class clsRespuestaAnamnesis
    {
        public int idPregunta { get; set; }
        public bool respuesta { get; set; }
        public string detalle { get; set; }
    }
}
