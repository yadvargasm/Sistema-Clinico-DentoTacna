using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>Reglas de negocio de los pacientes (ficha, anamnesis, historia clínica y plan). El formulario solo habla con esta clase.</summary>
    public class clsPaciente_N
    {
        public const int MayoriaEdad = 18;

        private readonly clsPaciente_D objPaciente = new clsPaciente_D();

        // ------------------------------------------------------------- Listas

        public List<clsPaciente> mtdListarPacientesActivos()
        {
            return objPaciente.mtdListarPacientesActivos().Rows.Cast<DataRow>().Select(FilaLista).ToList();
        }

        /// <summary>Busca por N.° de historia, documento o nombre. Texto vacío y programa null = todos.</summary>
        public List<clsPaciente> mtdBuscarPacientes(string texto, int? idPrograma)
        {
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
            return objPaciente.mtdListarProgramas().Rows.Cast<DataRow>().Select(f => new clsPrograma
            {
                idPrograma = Convert.ToInt32(f["IdPrograma"]),
                nombre = Convert.ToString(f["Nombre"]),
            }).ToList();
        }

        // -------------------------------------------------------------- Ficha

        /// <summary>La ficha completa del paciente (null si no existe).</summary>
        public clsPaciente mtdObtenerPaciente(int idPaciente)
        {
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

        /// <summary>
        /// Valida y guarda (registra si idPaciente = 0, si no actualiza).
        /// Al registrar deja en p.numeroHistoria el N.° que generó la BD.
        /// Devuelve false con el motivo en <paramref name="mensaje"/>.
        /// </summary>
        public bool mtdGuardarPaciente(clsPaciente p, out string mensaje)
        {
            p.numeroDocumento = Limpio(p.numeroDocumento).ToUpperInvariant();
            p.nombres = Limpio(p.nombres);
            p.apellidos = Limpio(p.apellidos);
            p.telefono = Limpio(p.telefono);
            p.correo = Limpio(p.correo);
            p.direccion = Limpio(p.direccion);
            p.motivoConsulta = Limpio(p.motivoConsulta);
            p.nombreResponsable = Limpio(p.nombreResponsable);
            p.dniResponsable = Limpio(p.dniResponsable);

            // El responsable legal solo se guarda para menores de edad.
            int? edad = p.Edad(DateTime.Today);
            if (edad == null || edad >= MayoriaEdad)
            {
                p.nombreResponsable = "";
                p.dniResponsable = "";
            }

            mensaje = Validar(p, edad);
            if (mensaje != null) return false;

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
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // Otro usuario registró el mismo documento hace un instante.
                mensaje = "Ese documento ya está registrado en otro paciente.";
                return false;
            }

            mensaje = "";
            return true;
        }

        /// <summary>Baja lógica: el paciente deja de aparecer, pero sus citas, atenciones y pagos se conservan.</summary>
        public void mtdDesactivarPaciente(int idPaciente)
        {
            objPaciente.mtdDesactivarPaciente(idPaciente);
        }

        private static string Validar(clsPaciente p, int? edad)
        {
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

            if (p.nombres == "" || p.apellidos == "") return "Ingrese nombres y apellidos.";
            if (p.nombres.Length > 60 || p.apellidos.Length > 60) return "Nombres y apellidos admiten como máximo 60 caracteres cada uno.";

            if (p.fechaNacimiento.HasValue)
            {
                if (p.fechaNacimiento.Value.Date > DateTime.Today) return "La fecha de nacimiento no puede ser futura.";
                if (edad > 120) return "Revise la fecha de nacimiento.";
            }
            if (p.sexo != "F" && p.sexo != "M") return "Seleccione el sexo del paciente.";

            if (p.telefono == "") return "Ingrese el teléfono.";
            if (p.telefono.Length > 20 || p.telefono.Count(char.IsDigit) < 6 ||
                !p.telefono.All(c => char.IsDigit(c) || c == ' ' || c == '+' || c == '-'))
                return "El teléfono solo admite números, espacios, + y - (máximo 20).";
            if (p.correo.Length > 100 || (p.correo != "" && (!p.correo.Contains("@") || !p.correo.Contains("."))))
                return "El correo no es válido.";
            if (p.direccion.Length > 200) return "El domicilio admite como máximo 200 caracteres.";
            if (p.motivoConsulta.Length > 300) return "El motivo de consulta admite como máximo 300 caracteres.";
            if (p.idPrograma <= 0) return "Seleccione el programa.";

            if (edad < MayoriaEdad)
            {
                if (p.nombreResponsable == "") return "El paciente es menor de edad: ingrese el nombre del responsable legal.";
                if (p.nombreResponsable.Length > 120) return "El nombre del responsable admite como máximo 120 caracteres.";
                if (!EsDni(p.dniResponsable)) return "El DNI del responsable debe tener exactamente 8 dígitos.";
            }
            return null;
        }

        // ---------------------------------------------------------- Anamnesis

        public List<clsPreguntaAnamnesis> mtdListarPreguntasAnamnesis()
        {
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
            return objPaciente.mtdListarAnamnesis(idPaciente).Rows.Cast<DataRow>().Select(f => new clsRespuestaAnamnesis
            {
                idPregunta = Convert.ToInt32(f["IdPregunta"]),
                respuesta = Convert.ToBoolean(f["Respuesta"]),
                detalle = Convert.ToString(f["Detalle"]),
            }).ToList();
        }

        /// <summary>Guarda todas las respuestas (SÍ y NO) y el texto "Otros". Devuelve false con el motivo.</summary>
        public bool mtdGuardarAnamnesis(int idPaciente, List<clsPreguntaAnamnesis> preguntas,
                                        List<clsRespuestaAnamnesis> respuestas, string otros, out string mensaje)
        {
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
            foreach (clsRespuestaAnamnesis r in respuestas)
            {
                r.detalle = r.respuesta ? Limpio(r.detalle) : "";   // el detalle solo vale si respondió SÍ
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

            objPaciente.mtdGuardarAnamnesis(idPaciente, respuestas, otros, null);
            mensaje = "";
            return true;
        }

        /// <summary>Texto de la alerta roja de la ficha, ej. "hipertensión arterial · alergia a medicamento (Penicilina)". Vacío si no hay alertas.</summary>
        public static string mtdTextoAlertas(List<clsPreguntaAnamnesis> preguntas, List<clsRespuestaAnamnesis> respuestas, string otros)
        {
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

        // ------------------------------------------------- Historia clínica

        public List<clsAtencion> mtdListarAtenciones(int idPaciente)
        {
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

        // ------------------------------------------------ Plan de tratamiento

        /// <summary>Texto general del plan activo ("" si aún no tiene plan).</summary>
        public string mtdObtenerObservacionesPlan(int idPaciente)
        {
            DataTable t = objPaciente.mtdObtenerPlanActivo(idPaciente);
            return t.Rows.Count == 0 ? "" : Convert.ToString(t.Rows[0]["Observaciones"]);
        }

        public List<clsPlanDetalle> mtdListarPlan(int idPaciente)
        {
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

        /// <summary>Agrega una fila al plan del paciente (crea el plan si no tiene). Devuelve false con el motivo.</summary>
        public bool mtdAgregarDetallePlan(clsPlanDetalle d, string observacionesPlan, out string mensaje)
        {
            d.piezaDental = Limpio(d.piezaDental);
            observacionesPlan = Limpio(observacionesPlan);

            if (d.idPaciente <= 0) mensaje = "Guarde primero los datos del paciente.";
            else if (d.idTratamiento <= 0) mensaje = "Seleccione el tratamiento.";
            else if (d.precio <= 0 || d.precio > 99999999m) mensaje = "Ingrese un total mayor que cero.";
            else if (d.piezaDental != "" && !EsPiezaFdi(d.piezaDental))
                mensaje = "La pieza dental debe ser un número FDI válido (11–48 permanentes, 51–85 temporales).";
            else if (observacionesPlan.Length > 500) mensaje = "La descripción del plan admite como máximo 500 caracteres.";
            else mensaje = null;
            if (mensaje != null) return false;

            d.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
            d.idPlanDetalle = objPaciente.mtdAgregarDetallePlan(d, observacionesPlan);
            mensaje = "";
            return true;
        }

        // ------------------------------------------------------------ Auxiliares

        private static clsPaciente FilaLista(DataRow f)
        {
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

        /// <summary>Numeración FDI: permanentes 11–18, 21–28, 31–38, 41–48; temporales 51–55, 61–65, 71–75, 81–85.</summary>
        public static bool EsPiezaFdi(string pieza)
        {
            int n;
            if (pieza.Length != 2 || !int.TryParse(pieza, out n)) return false;
            int cuadrante = n / 10, diente = n % 10;
            if (cuadrante >= 1 && cuadrante <= 4) return diente >= 1 && diente <= 8;
            if (cuadrante >= 5 && cuadrante <= 8) return diente >= 1 && diente <= 5;
            return false;
        }

        private static bool EsDni(string s)
        {
            return s != null && s.Length == 8 && s.All(char.IsDigit);
        }

        private static string Limpio(string s)
        {
            return (s ?? "").Trim();
        }

        private static DateTime? Fecha(object valor)
        {
            return valor == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(valor);
        }
    }
}
