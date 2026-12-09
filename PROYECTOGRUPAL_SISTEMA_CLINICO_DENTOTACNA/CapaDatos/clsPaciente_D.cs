using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    // capa de datos de pacientes: solo llama a los procedimientos almacenados
    public class clsPaciente_D
    {
        // conexión a la base de datos DentoTacnaDB
        private readonly clsConexion conexion = new clsConexion();

        public DataTable mtdListarPacientesActivos()
        {
            // obtiene todos los pacientes activos
            return Consultar(CrearComando("USP_ListarPacientesActivos"));
        }

        public DataTable mtdListarTiposDocumento()
        {
            // obtiene los tipos de documento para el combo
            return Consultar(CrearComando("USP_ListarTiposDocumento"));
        }

        public DataTable mtdListarProgramas()
        {
            // obtiene los programas de atención para el combo
            return Consultar(CrearComando("USP_ListarProgramas"));
        }

        public DataTable mtdBuscarPacientes(string texto, int? idPrograma)
        {
            // busca pacientes por DNI, nombre o número de historia
            SqlCommand cmd = CrearComando("USP_BuscarPacientes");
            cmd.Parameters.Add("@Texto", SqlDbType.NVarChar, 100).Value = Nulo(texto);
            cmd.Parameters.Add("@IdPrograma", SqlDbType.TinyInt).Value = idPrograma.HasValue ? (object)idPrograma.Value : DBNull.Value;
            return Consultar(cmd);
        }

        public DataTable mtdObtenerPaciente(int idPaciente)
        {
            // obtiene la ficha completa de un paciente
            return Consultar(ComandoPaciente("USP_ObtenerPaciente", idPaciente));
        }

        public DataTable mtdBuscarDocumento(int idTipoDocumento, string numeroDocumento, int idExcluir)
        {
            // revisa si el documento ya está registrado en otro paciente
            SqlCommand cmd = CrearComando("USP_BuscarDocumentoPaciente");
            cmd.Parameters.Add("@IdTipoDocumento", SqlDbType.TinyInt).Value = idTipoDocumento;
            cmd.Parameters.Add("@NumeroDocumento", SqlDbType.VarChar, 12).Value = numeroDocumento;
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idExcluir > 0 ? (object)idExcluir : DBNull.Value;
            return Consultar(cmd);
        }

        public int mtdRegistrarPaciente(clsPaciente p, out string numeroHistoria)
        {
            // registra un paciente nuevo y devuelve su id y número de historia
            using (SqlCommand cmd = CrearComando("USP_RegistrarPaciente"))
            {
                try
                {
                    AgregarParametros(cmd, p);
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = p.idUsuarioRegistro.HasValue ? 
                        (object)p.idUsuarioRegistro.Value : DBNull.Value;
                    // parámetros de salida: la BD devuelve el id y la historia generada
                    SqlParameter id = cmd.Parameters.Add("@IdPaciente", SqlDbType.Int);
                    id.Direction = ParameterDirection.Output;
                    SqlParameter historia = cmd.Parameters.Add("@NumeroHistoria", SqlDbType.VarChar, 10);
                    historia.Direction = ParameterDirection.Output;
                    cmd.Connection = conexion.mtdAbrirConexion();
                    cmd.ExecuteNonQuery();
                    numeroHistoria = Convert.ToString(historia.Value);
                    return Convert.ToInt32(id.Value);
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }

        public void mtdActualizarPaciente(clsPaciente p)
        {
            // guarda los cambios de los datos personales
            SqlCommand cmd = ComandoPaciente("USP_ActualizarPaciente", p.idPaciente);
            AgregarParametros(cmd, p);
            Ejecutar(cmd);
        }

        public void mtdDesactivarPaciente(int idPaciente)
        {
            // desactiva al paciente (no se borra de la BD)
            Ejecutar(ComandoPaciente("USP_DesactivarPaciente", idPaciente));
        }

        public DataTable mtdListarPreguntasAnamnesis()
        {
            // obtiene las preguntas del cuestionario de antecedentes
            return Consultar(CrearComando("USP_ListarPreguntasAnamnesis"));
        }

        public DataTable mtdListarAnamnesis(int idPaciente)
        {
            // obtiene las respuestas de antecedentes del paciente
            return Consultar(ComandoPaciente("USP_ListarAnamnesisPaciente", idPaciente));
        }

        public void mtdGuardarAnamnesis(int idPaciente, IList<clsRespuestaAnamnesis> respuestas, string otros, int? idOdontologo)
        {
            // guarda todas las respuestas de antecedentes en una sola transacción
            SqlConnection cn = conexion.mtdAbrirConexion();
            try
            {
                using (SqlTransaction tx = cn.BeginTransaction())
                {
                    // guardar cada respuesta (sí/no y detalle)
                    foreach (clsRespuestaAnamnesis r in respuestas)
                    {
                        using (SqlCommand cmd = ComandoPaciente("USP_GuardarRespuestaAnamnesis", idPaciente))
                        {
                            cmd.Connection = cn;
                            cmd.Transaction = tx;
                            cmd.Parameters.Add("@IdPregunta", SqlDbType.TinyInt).Value = r.idPregunta;
                            cmd.Parameters.Add("@Respuesta", SqlDbType.Bit).Value = r.respuesta;
                            cmd.Parameters.Add("@Detalle", SqlDbType.NVarChar, 200).Value = Nulo(r.detalle);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    // guardar el campo "otros" y el odontólogo que llenó la anamnesis
                    using (SqlCommand cmd = ComandoPaciente("USP_ActualizarAnamnesisPaciente", idPaciente))
                    {
                        cmd.Connection = cn;
                        cmd.Transaction = tx;
                        cmd.Parameters.Add("@Otros", SqlDbType.NVarChar, 500).Value = Nulo(otros);
                        cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = idOdontologo.HasValue ? (object)idOdontologo.Value : DBNull.Value;
                        cmd.ExecuteNonQuery();
                    }
                    // si todo salió bien se confirma; si algo falla no se guarda nada
                    tx.Commit();
                }
            }
            finally
            {
                conexion.mtdCerrarConexion();
            }
        }

        public DataTable mtdListarAtenciones(int idPaciente)
        {
            // obtiene la historia clínica (atenciones) del paciente
            return Consultar(ComandoPaciente("USP_ListarAtencionesPaciente", idPaciente));
        }

        public DataTable mtdObtenerPlanActivo(int idPaciente)
        {
            // obtiene el plan de tratamiento activo del paciente
            return Consultar(ComandoPaciente("USP_ObtenerPlanActivo", idPaciente));
        }

        public DataTable mtdListarPlan(int idPaciente)
        {
            // obtiene los tratamientos del plan con lo pagado y el saldo
            return Consultar(ComandoPaciente("USP_ListarPlanPaciente", idPaciente));
        }

        public int mtdAgregarDetallePlan(clsPlanDetalle d, string observacionesPlan)
        {
            // agrega un tratamiento al plan y devuelve su id
            using (SqlCommand cmd = ComandoPaciente("USP_AgregarDetallePlan", d.idPaciente))
            {
                try
                {
                    cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = d.idOdontologo.HasValue ? (object)d.idOdontologo.Value : DBNull.Value;
                    cmd.Parameters.Add("@IdTratamiento", SqlDbType.Int).Value = d.idTratamiento;
                    cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = d.fecha.HasValue ? (object)d.fecha.Value.Date : DBNull.Value;
                    cmd.Parameters.Add("@PiezaDental", SqlDbType.VarChar, 10).Value = Nulo(d.piezaDental);
                    // el precio se envía como decimal(10,2)
                    SqlParameter precio = cmd.Parameters.Add("@Precio", SqlDbType.Decimal);
                    precio.Precision = 10;
                    precio.Scale = 2;
                    precio.Value = d.precio;
                    cmd.Parameters.Add("@FirmaPaciente", SqlDbType.Bit).Value = d.firmaPaciente;
                    cmd.Parameters.Add("@Observaciones", SqlDbType.NVarChar, 500).Value = Nulo(observacionesPlan);
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = d.idUsuarioRegistro.HasValue ? (object)d.idUsuarioRegistro.Value : DBNull.Value;
                    SqlParameter id = cmd.Parameters.Add("@IdPlanDetalle", SqlDbType.Int);
                    id.Direction = ParameterDirection.Output;
                    cmd.Connection = conexion.mtdAbrirConexion();
                    cmd.ExecuteNonQuery();
                    return Convert.ToInt32(id.Value);
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }

        private static SqlCommand CrearComando(string procedimiento)
        {
            // crea el comando para ejecutar un procedimiento almacenado
            return new SqlCommand(procedimiento) { CommandType = CommandType.StoredProcedure };
        }

        private static SqlCommand ComandoPaciente(string procedimiento, int idPaciente)
        {
            // crea el comando y le agrega el id del paciente
            SqlCommand cmd = CrearComando(procedimiento);
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return cmd;
        }

        private DataTable Consultar(SqlCommand cmd)
        {
            // ejecuta una consulta y devuelve el resultado en una tabla
            using (cmd)
            {
                DataTable tabla = new DataTable();
                try
                {
                    cmd.Connection = conexion.mtdAbrirConexion();
                    using (SqlDataReader leer = cmd.ExecuteReader())
                    {
                        tabla.Load(leer);
                    }
                    return tabla;
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }

        private void Ejecutar(SqlCommand cmd)
        {
            // ejecuta un procedimiento que no devuelve filas
            using (cmd)
            {
                try
                {
                    cmd.Connection = conexion.mtdAbrirConexion();
                    cmd.ExecuteNonQuery();
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }

        private static void AgregarParametros(SqlCommand cmd, clsPaciente p)
        {
            // envía los datos del paciente como parámetros del procedimiento
            cmd.Parameters.Add("@IdTipoDocumento", SqlDbType.TinyInt).Value = p.idTipoDocumento;
            cmd.Parameters.Add("@NumeroDocumento", SqlDbType.VarChar, 12).Value = p.numeroDocumento;
            cmd.Parameters.Add("@Nombres", SqlDbType.NVarChar, 60).Value = p.nombres;
            cmd.Parameters.Add("@Apellidos", SqlDbType.NVarChar, 60).Value = p.apellidos;
            cmd.Parameters.Add("@FechaVerificacionReniec", SqlDbType.Date).Value =
            p.fechaVerificacionReniec.HasValue
            ? (object)p.fechaVerificacionReniec.Value.Date
            : DBNull.Value;
            cmd.Parameters.Add("@FechaNacimiento", SqlDbType.Date).Value = p.fechaNacimiento.HasValue ? (object)p.fechaNacimiento.Value.Date : DBNull.Value;
            cmd.Parameters.Add("@Sexo", SqlDbType.Char, 1).Value = Nulo(p.sexo);
            cmd.Parameters.Add("@Telefono", SqlDbType.VarChar, 20).Value = p.telefono;
            cmd.Parameters.Add("@Correo", SqlDbType.NVarChar, 100).Value = Nulo(p.correo);
            cmd.Parameters.Add("@Direccion", SqlDbType.NVarChar, 200).Value = Nulo(p.direccion);
            cmd.Parameters.Add("@MotivoConsulta", SqlDbType.NVarChar, 300).Value = Nulo(p.motivoConsulta);
            cmd.Parameters.Add("@IdPrograma", SqlDbType.TinyInt).Value = p.idPrograma;
            cmd.Parameters.Add("@NombreResponsable", SqlDbType.NVarChar, 120).Value = Nulo(p.nombreResponsable);
            cmd.Parameters.Add("@DNIResponsable", SqlDbType.Char, 8).Value = Nulo(p.dniResponsable);
        }

        private static object Nulo(string valor)
        {
            // si el texto está vacío se guarda NULL en la BD
            return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim();
        }
    }
}
