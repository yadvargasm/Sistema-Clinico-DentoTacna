using System.Threading.Tasks;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>
    /// Un modelo de IA que responde preguntas usando las consultas de solo lectura de clsAsistente_N.
    /// Hoy hay una implementación (ProveedorClaude). Si algún día se cambia de proveedor,
    /// basta con escribir otra clase que cumpla esta interfaz.
    /// </summary>
    public interface IProveedorIA
    {
        /// <summary>Nombre para mostrar en el formulario (ej. "Claude Haiku 5.5").</summary>
        string Nombre { get; }

        /// <summary>
        /// Responde una pregunta recordando las anteriores de la conversación.
        /// Lanza las excepciones del proveedor (sin internet, API key inválida...) para que
        /// clsAsistente_N pase al modo de palabras clave.
        /// </summary>
        Task<clsRespuestaAsistente> ResponderAsync(string pregunta);

        /// <summary>Olvida la conversación (botón "Borrar conversación").</summary>
        void Reiniciar();
    }
}
