using System.Threading.Tasks;
using CapaEntidad;

namespace CapaNegocio
{
    // contrato que debe cumplir cualquier IA del asistente (hoy solo ProveedorClaude);
    // si algún día se cambia de proveedor, basta con crear otra clase con estos métodos
    public interface IProveedorIA
    {
        // nombre que se muestra en el formulario, ej. "Claude Haiku 5.5"
        string Nombre { get; }

        // responde una pregunta recordando las anteriores de la conversación
        Task<clsRespuestaAsistente> ResponderAsync(string pregunta);

        // olvida la conversación (botón "Borrar conversación")
        void Reiniciar();
    }
}
