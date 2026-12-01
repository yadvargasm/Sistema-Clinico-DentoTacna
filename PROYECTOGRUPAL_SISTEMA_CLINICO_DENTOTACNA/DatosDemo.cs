using System;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    /// <summary>
    /// Datos de ejemplo de la versión 0.1 (los mismos del prototipo acordado con el doctor).
    /// SOLO para mostrar la interfaz mientras no exista la conexión a la base de datos.
    /// Pacientes, Citas, Atenciones y el Panel principal ya leen de la BD; lo que queda aquí lo usan
    /// Login, Mantenimiento y Pagos. Cuando esos módulos lean de la Capa de Negocio, esta clase se elimina.
    /// </summary>
    internal static class DatosDemo
    {

        /// <summary>Usuarios de prueba: usuario, nombre, rol, iniciales.</summary>
        public static readonly string[][] Usuarios =
        {
            new[] { "rtorres", "Rosa Torres", "Recepción", "RT" },
            new[] { "mquispe", "Dr. Martín Quispe", "Odontólogo", "MQ" },
            new[] { "admin", "Administrador", "Administrador", "AD" },
        };

        /// <summary>Código, nombre completo, N.° COP, especialidad, teléfono, estado.</summary>
        public static readonly object[][] Odontologos =
        {
            new object[] { "OD-01", "Dr. Martín Quispe Rojas", "24518", "Implantología", "987 220 145", "Activo" },
            new object[] { "OD-02", "Dra. Lucía Paredes Gil", "19876", "Ortodoncia", "952 301 774", "Activo" },
            new object[] { "OD-03", "Dra. Andrea Salazar Meza", "31204", "Odontopediatría", "945 662 018", "Activo" },
        };

        public static readonly string[] OdontologosLargo = { "Dr. Martín Quispe", "Dra. Lucía Paredes", "Dra. Andrea Salazar" };

        public static readonly string[] Especialidades = { "Odontología general", "Ortodoncia", "Implantología", "Endodoncia", "Odontopediatría" };

        /// <summary>Código, tratamiento, duración (min), precio.</summary>
        public static readonly object[][] Tratamientos =
        {
            new object[] { "TR-01", "Limpieza y profilaxis", 30, 120m },
            new object[] { "TR-02", "Resina compuesta", 45, 180m },
            new object[] { "TR-03", "Radiografía periapical", 15, 35m },
            new object[] { "TR-04", "Endodoncia molar", 90, 450m },
            new object[] { "TR-05", "Extracción simple", 30, 150m },
            new object[] { "TR-06", "Corona de porcelana", 60, 950m },
            new object[] { "TR-07", "Control de ortodoncia", 30, 250m },
            new object[] { "TR-08", "Instalación de brackets", 90, 1800m },
            new object[] { "TR-09", "Implante dental", 120, 3500m },
            new object[] { "TR-10", "Blanqueamiento", 60, 380m },
        };

        public static readonly string[] MetodosPago = { "Efectivo", "Tarjeta", "Yape", "Plin", "Transferencia" };
        public static readonly string[] Roles = { "Recepción", "Odontólogo", "Administrador" };

        /// <summary>Pagos — saldos del plan: tratamiento, pieza, fecha, total, a cuenta, saldo, seleccionado.</summary>
        public static readonly object[][] SaldosPlan =
        {
            new object[] { true, "Resina compuesta", "14", "22/11/2026", 180m, 0m },
            new object[] { true, "Radiografía periapical", "14", "05/11/2026", 35m, 0m },
            new object[] { false, "Corona de porcelana", "36", "—", 950m, 0m },
        };

        /// <summary>Pagos de hoy — hora, recibo, paciente, concepto, tipo, método, N.° operación, importe.</summary>
        public static readonly object[][] PagosHoy =
        {
            new object[] { "15:42", "R-004518", "Luis Fernández Soto", "Cuota ortodoncia", "A cuenta", "Yape", "08841523", 250m },
            new object[] { "12:10", "R-004517", "Valentina Rojas", "Sellantes", "Total", "Tarjeta", "VISA ···4417", 160m },
            new object[] { "11:05", "R-004516", "Jorge Mendoza Lazo", "Endodoncia 36", "Total", "Transferencia", "BCP 552301", 450m },
            new object[] { "10:30", "R-004515", "Carmen Huamán Ríos", "Limpieza", "Total", "Efectivo", "—", 120m },
            new object[] { "09:50", "R-004514", "Ricardo Gutiérrez Paz", "Implante pieza 46", "A cuenta", "Tarjeta", "MC ···2290", 1500m },
            new object[] { "09:15", "R-004513", "Patricia Núñez Vela", "Blanqueamiento", "Total", "Plin", "30019876", 380m },
        };

        /// <summary>Mantenimiento → Usuarios — usuario, nombre, rol, último ingreso, estado.</summary>
        public static readonly object[][] UsuariosTabla =
        {
            new object[] { "admin", "Administrador del sistema", "Administrador", "20/11/2026 12:44", "Activo" },
            new object[] { "mquispe", "Dr. Martín Quispe Rojas", "Odontólogo", "21/11/2026 18:10", "Activo" },
            new object[] { "rtorres", "Rosa Torres Lazo", "Recepción", "22/11/2026 08:00", "Activo" },
        };

    }
}
