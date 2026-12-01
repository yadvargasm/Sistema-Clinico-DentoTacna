namespace CapaEntidad
{
    /// <summary>Indicadores del panel principal (USP_PanelIndicadores).</summary>
    public class clsIndicadoresPanel
    {
        public int citasHoy { get; set; }
        public int atendidas { get; set; }
        public int sinConfirmar { get; set; }
        public int citasManana { get; set; }
        public int recordatoriosPendientes { get; set; }
        public decimal cobradoHoy { get; set; }
        public decimal saldosPendientes { get; set; }
    }

    /// <summary>Lo que el recuadro "Próximo paciente" muestra además de la ficha (USP_ResumenPacientePanel).</summary>
    public class clsResumenPaciente
    {
        /// <summary>Alertas de la anamnesis ("" si no tiene).</summary>
        public string alertas { get; set; }
        public decimal saldo { get; set; }
        /// <summary>Último consentimiento: true firmado, false sin firmar, null si no tiene ninguno.</summary>
        public bool? consentimientoFirmado { get; set; }
    }
}
