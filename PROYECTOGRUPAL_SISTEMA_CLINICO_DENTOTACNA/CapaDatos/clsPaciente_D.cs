using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    /// <summary>
    /// Acceso a dbo.Paciente, su anamnesis, su historia clínica y su plan de tratamiento.
    /// Solo ejecuta procedimientos almacenados; las reglas van en CapaNegocio.
    /// </summary>
    public class clsPaciente_D
    {
        private readonly clsConexion conexion = new clsConexion();

        // ------------------------------------------------------------- Listas

        public DataTable mtdListarPacientesActivos()
        {
            return Consultar(CrearComando("USP_ListarPacientesActivos"));
        }

        public DataTable mtdListarTiposDocumento()
        {
            return Consultar(CrearComando("USP_ListarTiposDocumento"));
        }

        public DataTable mtdListarProgramas()
        {
            return Consultar(CrearComando("USP_ListarProgramas"));
        }

        /// <summary>Texto y programa opcionales (null = sin filtrar).</summary>
        public DataTable mtdBuscarPacientes(string texto, int? idPrograma)
        {
            SqlCommand cmd = CrearComando("USP_BuscarPacientes");
            cmd.Parameters.Add("@Texto", SqlDbType.NVarChar, 100).Value = Nulo(texto);
            cmd.Parameters.Add("@IdPrograma", SqlDbType.TinyInt).Value = idPrograma.HasValue ? (object)idPrograma.Value : DBNull.Value;
            return Consultar(cmd);
        }

        // -------------------------------------------------------------- Ficha

        public DataTable mtdObtenerPaciente(int idPaciente)
        {
            return Consultar(ComandoPaciente("USP_ObtenerPaciente", idPaciente));
        }

        /// <summary>Paciente que ya usa ese documento, sin contar a <paramref name="idExcluir"/> (0 si es nuevo).</summary>
        public DataTable mtdBuscarDocumento(int idTipoDocumento, string numeroDocumento, int idExcluir)
        {
            SqlCommand cmd = CrearComando("USP_BuscarDocumentoPaciente");
            cmd.Parameters.Add("@IdTipoDocumento", SqlDbType.TinyInt).Value = idTipoDocumento;
            cmd.Parameters.Add("@NumeroDocumento", SqlDbType.VarChar, 12).Value = numeroDocumento;
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idExcluir > 0 ? (object)idExcluir : DBNull.Value;
            return Consultar(cmd);
        }

        /// <summary>Inserta el paciente; devuelve el Id y deja en <paramref name="numeroHistoria"/> el N.° generado.</summary>
        public int mtdRegistrarPaciente(clsPaciente p, out string numeroHistoria)
        {
            using (SqlCommand cmd = CrearComando("USP_RegistrarPaciente"))
            {
                try
                {
                    AgregarParametros(cmd, p);
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = p.idUsuarioRegistro.HasValue ? (object)p.idUsuarioRegistro.Value : DBNull.Value;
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
            SqlCommand cmd = ComandoPaciente("USP_ActualizarPaciente", p.idPaciente);
            AgregarParametros(cmd, p);
            Ejecutar(cmd);
        }

        public void mtdDesactivarPaciente(int idPaciente)
        {
            Ejecutar(ComandoPaciente("USP_DesactivarPaciente", idPaciente));
        }

        // ---------------------------------------------------------- Anamnesis

        public DataTable mtdListarPreguntasAnamnesis()
        {
            return Consultar(CrearComando("USP_ListarPreguntasAnamnesis"));
        }

        public DataTable mtdListarAnamnesis(int idPaciente)
        {
            return Consultar(ComandoPaciente("USP_ListarAnamnesisPaciente", idPaciente));
        }

        /// <summary>Guarda todas las respuestas y el texto "Otros" en una sola transacción (o todo o nada).</summary>
        public void mtdGuardarAnamnesis(int idPaciente, IList<clsRespuestaAnamnesis> respuestas, string otros, int? idOdontologo)
        {
            SqlConnection cn = conexion.mtdAbrirConexion();
            try
            {
                using (SqlTransaction tx = cn.BeginTransaction())
                {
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
                    using (SqlCommand cmd = ComandoPaciente("USP_ActualizarAnamnesisPaciente", idPaciente))
                    {
                        cmd.Connection = cn;
                        cmd.Transaction = tx;
                        cmd.Parameters.Add("@Otros", SqlDbType.NVarChar, 500).Value = Nulo(otros);
                        cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = idOdontologo.HasValue ? (object)idOdontologo.Value : DBNull.Value;
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();   // si algo falla antes, el using deshace la transacción
                }
            }
            finally
            {
                conexion.mtdCerrarConexion();
            }
        }

        // ------------------------------------------- Historia clínica y plan

        public DataTable mtdListarAtenciones(int idPaciente)
        {
            return Consultar(ComandoPaciente("USP_ListarAtencionesPaciente", idPaciente));
        }

        public DataTable mtdObtenerPlanActivo(int idPaciente)
        {
            return Consultar(ComandoPaciente("USP_ObtenerPlanActivo", idPaciente));
        }

        public DataTable mtdListarPlan(int idPaciente)
        {
            return Consultar(ComandoPaciente("USP_ListarPlanPaciente", idPaciente));
        }

        /// <summary>Agrega una fila al plan activo (lo crea si no existe) y devuelve su Id.</summary>
        public int mtdAgregarDetallePlan(clsPlanDetalle d, string observacionesPlan)
        {
            using (SqlCommand cmd = ComandoPaciente("USP_AgregarDetallePlan", d.idPaciente))
            {
                try
                {
                    cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = d.idOdontologo.HasValue ? (object)d.idOdontologo.Value : DBNull.Value;
                    cmd.Parameters.Add("@IdTratamiento", SqlDbType.Int).Value = d.idTratamiento;
                    cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = d.fecha.HasValue ? (object)d.fecha.Value.Date : DBNull.Value;
                    cmd.Parameters.Add("@PiezaDental", SqlDbType.VarChar, 10).Value = Nulo(d.piezaDental);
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

        // ------------------------------------------------------------ Auxiliares

        private static SqlCommand CrearComando(string procedimiento)
        {
            return new SqlCommand(procedimiento) { CommandType = CommandType.StoredProcedure };
        }

        private static SqlCommand ComandoPaciente(string procedimiento, int idPaciente)
        {
            SqlCommand cmd = CrearComando(procedimiento);
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return cmd;
        }

        private DataTable Consultar(SqlCommand cmd)
        {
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
            return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim();
        }
    }
}
