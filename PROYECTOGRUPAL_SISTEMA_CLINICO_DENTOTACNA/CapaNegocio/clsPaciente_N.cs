using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    // capa de negocio de pacientes: valida los datos antes de enviarlos a la BD
    public class clsPaciente_N
    {
        // edad desde la que el paciente ya no necesita responsable legal
        public const int MayoriaEdad = 18;

        // objeto de la capa de datos para llamar a los procedimientos
        private readonly clsPaciente_D objPaciente = new clsPaciente_D();

        public List<clsPaciente> mtdListarPacientesActivos()
        {
            // obtiene los pacientes activos como lista de objetos
            return objPaciente.mtdListarPacientesActivos().Rows.Cast<DataRow>().Select(FilaLista).ToList();
        }

        public List<clsPaciente> mtdBuscarPacientes(string texto, int? idPrograma)
        {
            // busca pacientes por DNI, nombre o historia (máximo 100 caracteres)
            texto = (texto ?? "").Trim();
            if (texto.Length > 100) texto = texto.Substring(0, 100);
            return objPaciente.mtdBuscarPacientes(texto, idPrograma).Rows.Cast<DataRow>().Select(f =>
            {
                clsPaciente p = FilaLista(f);
                p.idPrograma = Convert.ToInt32(f["IdPrograma"]);
                p.programa = Convert.ToString(f["Programa"]);
                return p;
            }).ToList();
        }

        public List<clsTipoDocumento> mtdListarTiposDocumento()
        {
            // convierte cada fila de la BD en un tipo de documento
            return objPaciente.mtdListarTiposDocumento().Rows.Cast<DataRow>().Select(f => new clsTipoDocumento
            {
                idTipoDocumento = Convert.ToInt32(f["IdTipoDocumento"]),
                codigo = Convert.ToString(f["Codigo"]),
                nombre = Convert.ToString(f["Nombre"]),
                longitudMax = Convert.ToInt32(f["LongitudMax"]),
            }).ToList();
        }

        public List<clsPrograma> mtdListarProgramas()
        {
            // convierte cada fila de la BD en un programa
            return objPaciente.mtdListarProgramas().Rows.Cast<DataRow>().Select(f => new clsPrograma
            {
                idPrograma = Convert.ToInt32(f["IdPrograma"]),
                nombre = Convert.ToString(f["Nombre"]),
            }).ToList();
        }

        public clsPaciente mtdObtenerPaciente(int idPaciente)
        {
            // obtiene la ficha completa del paciente; null si no existe
            DataTable t = objPaciente.mtdObtenerPaciente(idPaciente);
            if (t.Rows.Count == 0) return null;
            DataRow f = t.Rows[0];
            return new clsPaciente
            {
                idPaciente = Convert.ToInt32(f["IdPaciente"]),
                numeroHistoria = Convert.ToString(f["NumeroHistoria"]),
                idTipoDocumento = Convert.ToInt32(f["IdTipoDocumento"]),
                numeroDocumento = Convert.ToString(f["NumeroDocumento"]),
                fechaVerificacionReniec = Fecha(f["FechaVerificacionReniec"]),
                nombres = Convert.ToString(f["Nombres"]),
                apellidos = Convert.ToString(f["Apellidos"]),
                fechaNacimiento = Fecha(f["FechaNacimiento"]),
                sexo = f["Sexo"] == DBNull.Value ? null : Convert.ToString(f["Sexo"]),
                telefono = Convert.ToString(f["Telefono"]),
                correo = Convert.ToString(f["Correo"]),
                direccion = Convert.ToString(f["Direccion"]),
                motivoConsulta = Convert.ToString(f["MotivoConsulta"]),
                idPrograma = Convert.ToInt32(f["IdPrograma"]),
                programa = Convert.ToString(f["Programa"]),
                nombreResponsable = Convert.ToString(f["NombreResponsable"]),
                dniResponsable = Convert.ToString(f["DNIResponsable"]),
                anamnesisOtros = Convert.ToString(f["AnamnesisOtros"]),
                fechaAnamnesis = Fecha(f["FechaAnamnesis"]),
                odontologoAnamnesis = Convert.ToString(f["OdontologoAnamnesis"]),
            };
        }

        public bool mtdGuardarPaciente(clsPaciente p, out string mensaje)
        {
            // registra o actualiza un paciente; devuelve false con el motivo si algo está mal
            p.numeroDocumento = Limpio(p.numeroDocumento).ToUpperInvariant();
            p.nombres = Limpio(p.nombres);
            p.apellidos = Limpio(p.apellidos);
            p.telefono = Limpio(p.telefono);
            p.correo = Limpio(p.correo);
            p.direccion = Limpio(p.direccion);
            p.motivoConsulta = Limpio(p.motivoConsulta);
            p.nombreResponsable = Limpio(p.nombreResponsable);
            p.dniResponsable = Limpio(p.dniResponsable);

            // si es mayor de edad, no se guarda responsable legal
            int? edad = p.Edad(DateTime.Today);
            if (edad == null || edad >= MayoriaEdad)
            {
                p.nombreResponsable = "";
                p.dniResponsable = "";
            }

            // validar los datos del formulario
            mensaje = Validar(p, edad);
            if (mensaje != null) return false;

            // verificar que el documento no esté registrado en otro paciente
            DataTable otro = objPaciente.mtdBuscarDocumento(p.idTipoDocumento, p.numeroDocumento, p.idPaciente);
            if (otro.Rows.Count > 0)
            {
                DataRow f = otro.Rows[0];
                mensaje = "Ese documento ya pertenece a " + f["Paciente"] + " (" + f["NumeroHistoria"] + ")" +
                          (Convert.ToBoolean(f["Activo"]) ? "." : ", que está dado de baja.");
                return false;
            }

            try
            {
                // si es nuevo se registra (la BD genera el número de historia); si no, se actualiza
                if (p.idPaciente == 0)
                {
                    string historia;
                    p.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
                    p.idPaciente = objPaciente.mtdRegistrarPaciente(p, out historia);
                    p.numeroHistoria = historia;
                }
                else
                {
                    objPaciente.mtdActualizarPaciente(p);
                }
            }
            // error de la BD por documento duplicado
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                mensaje = "Ese documento ya está registrado en otro paciente.";
                return false;
            }

            mensaje = "";
            return true;
        }

        public void mtdDesactivarPaciente(int idPaciente)
        {
            // da de baja al paciente sin borrarlo
            objPaciente.mtdDesactivarPaciente(idPaciente);
        }

        private static string Validar(clsPaciente p, int? edad)
        {
            // revisa cada campo y devuelve el primer error encontrado (null = todo bien)
            // documento: el DNI debe tener 8 dígitos; los otros, hasta 12 caracteres
            if (p.idTipoDocumento <= 0) return "Seleccione el tipo de documento.";
            if (p.numeroDocumento == "") return "Ingrese el número de documento.";
            if (p.idTipoDocumento == clsTipoDocumento.DNI)
            {
                if (!EsDni(p.numeroDocumento)) return "El DNI debe tener exactamente 8 dígitos.";
            }
            else if (p.numeroDocumento.Length > 12 || !p.numeroDocumento.All(c => char.IsLetterOrDigit(c) || c == '.' || c == '-'))
            {
                return "El documento admite letras, números, puntos y guiones (máximo 12).";
            }

            // nombres y apellidos obligatorios
            if (p.nombres == "" || p.apellidos == "") return "Ingrese nombres y apellidos.";
            if (p.nombres.Length > 60 || p.apellidos.Length > 60) return "Nombres y apellidos admiten como máximo 60 caracteres cada uno.";

            // fecha de nacimiento y sexo
            if (p.fechaNacimiento.HasValue)
            {
                if (p.fechaNacimiento.Value.Date > DateTime.Today) return "La fecha de nacimiento no puede ser futura.";
                if (edad > 120) return "Revise la fecha de nacimiento.";
            }
            if (p.sexo != "F" && p.sexo != "M") return "Seleccione el sexo del paciente.";

            // datos de contacto
            if (p.telefono == "") return "Ingrese el teléfono.";
            if (p.telefono.Length > 20 || p.telefono.Count(char.IsDigit) < 6 ||
                !p.telefono.All(c => char.IsDigit(c) || c == ' ' || c == '+' || c == '-'))
                return "El teléfono solo admite números, espacios, + y - (máximo 20).";
            if (p.correo.Length > 100 || (p.correo != "" && (!p.correo.Contains("@") || !p.correo.Contains("."))))
                return "El correo no es válido.";
            if (p.direccion.Length > 200) return "El domicilio admite como máximo 200 caracteres.";
            if (p.motivoConsulta.Length > 300) return "El motivo de consulta admite como máximo 300 caracteres.";
            if (p.idPrograma <= 0) return "Seleccione el programa.";

            // si es menor de edad, el responsable legal es obligatorio
            if (edad < MayoriaEdad)
            {
                if (p.nombreResponsable == "") return "El paciente es menor de edad: ingrese el nombre del responsable legal.";
                if (p.nombreResponsable.Length > 120) return "El nombre del responsable admite como máximo 120 caracteres.";
                if (!EsDni(p.dniResponsable)) return "El DNI del responsable debe tener exactamente 8 dígitos.";
            }
            return null;
        }

        public List<clsPreguntaAnamnesis> mtdListarPreguntasAnamnesis()
        {
            // obtiene las preguntas del cuestionario de antecedentes
            return objPaciente.mtdListarPreguntasAnamnesis().Rows.Cast<DataRow>().Select(f => new clsPreguntaAnamnesis
            {
                idPregunta = Convert.ToInt32(f["IdPregunta"]),
                pregunta = Convert.ToString(f["Pregunta"]),
                textoAlerta = Convert.ToString(f["TextoAlerta"]),
                requiereDetalle = Convert.ToBoolean(f["RequiereDetalle"]),
                textoAyuda = Convert.ToString(f["TextoAyuda"]),
            }).ToList();
        }

        public List<clsRespuestaAnamnesis> mtdListarAnamnesis(int idPaciente)
        {
            // obtiene las respuestas que dio el paciente
            return objPaciente.mtdListarAnamnesis(idPaciente).Rows.Cast<DataRow>().Select(f => new clsRespuestaAnamnesis
            {
                idPregunta = Convert.ToInt32(f["IdPregunta"]),
                respuesta = Convert.ToBoolean(f["Respuesta"]),
                detalle = Convert.ToString(f["Detalle"]),
            }).ToList();
        }

        public bool mtdGuardarAnamnesis(int idPaciente, List<clsPreguntaAnamnesis> preguntas,
                                        List<clsRespuestaAnamnesis> respuestas, string otros, out string mensaje)
        {
            // valida y guarda los antecedentes del paciente
            otros = Limpio(otros);
            if (idPaciente <= 0)
            {
                mensaje = "Guarde primero los datos del paciente.";
                return false;
            }
            if (otros.Length > 500)
            {
                mensaje = "\"Otros\" admite como máximo 500 caracteres.";
                return false;
            }
            // cada respuesta "sí" que pide detalle debe tenerlo
            foreach (clsRespuestaAnamnesis r in respuestas)
            {
                r.detalle = r.respuesta ? Limpio(r.detalle) : "";
                clsPreguntaAnamnesis q = preguntas.FirstOrDefault(x => x.idPregunta == r.idPregunta);
                if (r.detalle.Length > 200)
                {
                    mensaje = "El detalle admite como máximo 200 caracteres.";
                    return false;
                }
                if (q != null && q.requiereDetalle && r.respuesta && r.detalle == "")
                {
                    mensaje = "Indique el detalle de: " + q.pregunta;
                    return false;
                }
            }

            // guardar todas las respuestas en la BD
            objPaciente.mtdGuardarAnamnesis(idPaciente, respuestas, otros, null);
            mensaje = "";
            return true;
        }

        public static string mtdTextoAlertas(List<clsPreguntaAnamnesis> preguntas, List<clsRespuestaAnamnesis> respuestas, string otros)
        {
            // arma el texto de alertas médicas a partir de las respuestas "sí"
            var lista = new List<string>();
            foreach (clsPreguntaAnamnesis q in preguntas)
            {
                clsRespuestaAnamnesis r = respuestas.FirstOrDefault(x => x.idPregunta == q.idPregunta);
                if (r == null || !r.respuesta) continue;
                string detalle = Limpio(r.detalle);
                lista.Add(q.textoAlerta + (detalle == "" ? "" : " (" + detalle + ")"));
            }
            if (Limpio(otros) != "") lista.Add(Limpio(otros));
            return string.Join(" · ", lista);
        }

        public List<clsAtencion> mtdListarAtenciones(int idPaciente)
        {
            // obtiene la historia clínica (atenciones) del paciente
            return objPaciente.mtdListarAtenciones(idPaciente).Rows.Cast<DataRow>().Select(f => new clsAtencion
            {
                idAtencion = Convert.ToInt32(f["IdAtencion"]),
                idPaciente = idPaciente,
                fecha = Convert.ToDateTime(f["Fecha"]),
                odontologo = Convert.ToString(f["Odontologo"]),
                piezaDental = Convert.ToString(f["PiezaDental"]),
                motivo = Convert.ToString(f["Motivo"]),
                diagnostico = Convert.ToString(f["Diagnostico"]),
                procedimiento = Convert.ToString(f["Procedimiento"]),
                idCita = f["IdCita"] == DBNull.Value ? (int?)null : Convert.ToInt32(f["IdCita"]),
            }).ToList();
        }

        public string mtdObtenerObservacionesPlan(int idPaciente)
        {
            // obtiene la descripción del plan de tratamiento activo
            DataTable t = objPaciente.mtdObtenerPlanActivo(idPaciente);
            return t.Rows.Count == 0 ? "" : Convert.ToString(t.Rows[0]["Observaciones"]);
        }

        public List<clsPlanDetalle> mtdListarPlan(int idPaciente)
        {
            // obtiene los tratamientos del plan con lo pagado y el saldo
            return objPaciente.mtdListarPlan(idPaciente).Rows.Cast<DataRow>().Select(f => new clsPlanDetalle
            {
                idPlanDetalle = Convert.ToInt32(f["IdPlanDetalle"]),
                idPlan = Convert.ToInt32(f["IdPlan"]),
                idPaciente = idPaciente,
                fecha = Fecha(f["Fecha"]),
                odontologo = Convert.ToString(f["Odontologo"]),
                tratamiento = Convert.ToString(f["Tratamiento"]),
                piezaDental = Convert.ToString(f["PiezaDental"]),
                precio = Convert.ToDecimal(f["Total"]),
                aCuenta = Convert.ToDecimal(f["ACuenta"]),
                saldo = Convert.ToDecimal(f["Saldo"]),
                firmaPaciente = Convert.ToBoolean(f["FirmaPaciente"]),
                estado = Convert.ToString(f["Estado"]),
            }).ToList();
        }

        public bool mtdAgregarDetallePlan(clsPlanDetalle d, string observacionesPlan, out string mensaje)
        {
            // valida y agrega un tratamiento al plan del paciente
            d.piezaDental = Limpio(d.piezaDental);
            observacionesPlan = Limpio(observacionesPlan);

            // validaciones: paciente guardado, tratamiento, total y pieza dental
            if (d.idPaciente <= 0) mensaje = "Guarde primero los datos del paciente.";
            else if (d.idTratamiento <= 0) mensaje = "Seleccione el tratamiento.";
            else if (d.precio <= 0 || d.precio > 99999999m) mensaje = "Ingrese un total mayor que cero.";
            else if (d.piezaDental != "" && !EsPiezaFdi(d.piezaDental))
                mensaje = "La pieza dental debe ser un número FDI válido (11–48 permanentes, 51–85 temporales).";
            else if (observacionesPlan.Length > 500) mensaje = "La descripción del plan admite como máximo 500 caracteres.";
            else mensaje = null;
            if (mensaje != null) return false;

            // guardar en la BD con el usuario que inició sesión
            d.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
            d.idPlanDetalle = objPaciente.mtdAgregarDetallePlan(d, observacionesPlan);
            mensaje = "";
            return true;
        }

        private static clsPaciente FilaLista(DataRow f)
        {
            // convierte una fila de la BD en un paciente (solo datos de la lista)
            return new clsPaciente
            {
                idPaciente = Convert.ToInt32(f["IdPaciente"]),
                numeroHistoria = Convert.ToString(f["NumeroHistoria"]),
                nombres = Convert.ToString(f["Nombres"]),
                apellidos = Convert.ToString(f["Apellidos"]),
                numeroDocumento = Convert.ToString(f["NumeroDocumento"]),
                telefono = Convert.ToString(f["Telefono"]),
            };
        }

        public static bool EsPiezaFdi(string pieza)
        {
            // valida la pieza dental con la numeración FDI (11-48 permanentes, 51-85 temporales)
            int n;
            if (pieza.Length != 2 || !int.TryParse(pieza, out n)) return false;
            int cuadrante = n / 10, diente = n % 10;
            if (cuadrante >= 1 && cuadrante <= 4) return diente >= 1 && diente <= 8;
            if (cuadrante >= 5 && cuadrante <= 8) return diente >= 1 && diente <= 5;
            return false;
        }

        private static bool EsDni(string s)
        {
            // un DNI tiene exactamente 8 dígitos
            return s != null && s.Length == 8 && s.All(char.IsDigit);
        }

        private static string Limpio(string s)
        {
            // quita espacios al inicio y al final (null pasa a "")
            return (s ?? "").Trim();
        }

        private static DateTime? Fecha(object valor)
        {
            // convierte un valor de la BD en fecha (NULL pasa a null)
            return valor == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(valor);
        }
    }
}
