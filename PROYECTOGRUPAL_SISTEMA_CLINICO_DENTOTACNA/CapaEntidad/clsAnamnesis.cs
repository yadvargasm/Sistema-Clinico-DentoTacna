namespace CapaEntidad
{
    /// <summary>Una pregunta SÍ/NO de la anamnesis (tabla dbo.PreguntaAnamnesis).</summary>
    public class clsPreguntaAnamnesis
    {
        public int idPregunta { get; set; }
        public string pregunta { get; set; }
        /// <summary>Texto que se muestra como alerta cuando la respuesta es SÍ, ej. "alergia a medicamento".</summary>
        public string textoAlerta { get; set; }
        public bool requiereDetalle { get; set; }
        /// <summary>Texto de ayuda del detalle, ej. "¿A qué medicamento?".</summary>
        public string textoAyuda { get; set; }
    }

    /// <summary>La respuesta de un paciente a una pregunta (tabla dbo.PacienteAnamnesis).</summary>
    public class clsRespuestaAnamnesis
    {
        public int idPregunta { get; set; }
        public bool respuesta { get; set; }
        public string detalle { get; set; }
    }
}
