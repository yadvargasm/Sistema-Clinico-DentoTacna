using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaEntidad
{
    public class clsRespuestaReniec
    {
        public bool success { get; set; }
        public string message { get; set; }
        public clsDatosReniec data { get; set; }
    }

    public class clsDatosReniec
    {
        public string dni { get; set; }
        public string digito_verificador { get; set; }
        public string nombres { get; set; }
        public string apellido_paterno { get; set; }
        public string apellido_materno { get; set; }
    }
}
