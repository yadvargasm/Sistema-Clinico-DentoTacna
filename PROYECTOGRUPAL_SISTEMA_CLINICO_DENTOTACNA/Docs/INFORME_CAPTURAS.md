# Informe — Capturas que deben ir (parte de Gustavo)

**Alcance:**
- Pacientes, Citas, Atenciones y Panel principal.
- Asistente IA.

Lista de capturas para el informe, en el orden en que conviene presentarlas.
Cada una indica **qué abrir** y **qué debe verse**.
Los números de línea son del código al 07/12/2026 y pueden moverse un poco si se edita.

**Antes de empezar:**
- En Citas, crear 3 o 4 citas para **hoy** y 2 para **mañana**, con pacientes distintos y al menos una "Sin confirmar".
  Sin esto, el panel principal sale vacío.
- En las capturas, **no mostrar** la API key de Anthropic, la cadena de conexión con usuario y clave, ni tokens.

---

## 1. Arquitectura y conexión

| # | Captura | Qué debe verse |
|---|---|---|
| 1.1 | **Explorador de soluciones** de Visual Studio, con los 4 proyectos expandidos | `CapaEntidad`, `CapaDatos`, `CapaNegocio` y el proyecto de formularios, con las clases nuevas de cada capa |
| 1.2 | **Referencias** entre proyectos | Formularios → Negocio → Datos → Entidad |
| 1.3 | `CapaDatos/clsConexion.cs` | Lee la cadena `DentoTacnaDB` de `App.config` (o de la variable `DENTOTACNA_CONEXION`), y los métodos `mtdAbrirConexion` y `mtdCerrarConexion` |
| 1.4 | `App.config`, bloque `<connectionStrings>` | La cadena `DentoTacnaDB` (con LocalDB o `.`, **sin** usuario ni clave) |
| 1.5 | **SSMS** (o el Explorador de objetos de SQL Server en VS), con la BD `DentoTacnaDB` expandida | Tablas `Paciente`, `Cita`, `Atencion`, `PlanTratamiento`, `ConsultaAsistente`, etc.; vistas `vw_Citas`, `vw_Atenciones`, `vw_SaldoPaciente`; carpeta de procedimientos con los `USP_` |
| 1.6 | **Diagrama de la BD** (Database Diagram en SSMS) con Paciente, Cita, Atencion, Odontologo, Tratamiento, EstadoCita y PlanTratamiento | Las relaciones (FK) entre las tablas de estos módulos |

---

## 2. Pacientes

### Código

| # | Captura | Qué debe verse |
|---|---|---|
| 2.1 | `CapaEntidad/clsPaciente.cs` | Propiedades del paciente, `NombreCompleto` y `Edad()` |
| 2.2 | `CapaEntidad/clsAnamnesis.cs` y `clsPlanDetalle.cs` | Entidades de la anamnesis y del plan |
| 2.3 | `CapaDatos/clsPaciente_D.cs`, método `mtdGuardarAnamnesis` (línea ~111) | La `SqlTransaction`: guarda las 12 respuestas o ninguna |
| 2.4 | `CapaNegocio/clsPaciente_N.cs`, método `mtdGuardarPaciente` (línea ~93) | Validaciones: DNI de 8 dígitos, documento repetido, responsable si es menor, correo y teléfono |
| 2.5 | SQL: `USP_BuscarPacientes` (línea ~901 de `DentoTacnaDB.sql`) | Búsqueda por historia, documento o nombre en cualquier orden |
| 2.6 | SQL: `USP_AgregarDetallePlan` (línea ~1140) | Crea el plan si no existe y agrega la fila, en una transacción |

### Funcionamiento

| # | Captura | Qué debe verse |
|---|---|---|
| 2.7 | Formulario **Pacientes**, pestaña Datos, con un paciente abierto | Lista a la izquierda y ficha completa; el N.° de historia generado |
| 2.8 | Búsqueda **por DNI** (escribir parte del DNI y Enter) | La lista filtrada |
| 2.9 | Búsqueda **por nombre** y otra **por N.° de historia** (dos capturas) | Que funcionan las tres formas de búsqueda |
| 2.10 | **Registrar** un paciente nuevo, con el mensaje de éxito | El N.° de historia asignado por la BD |
| 2.11 | **Validación**: DNI de 7 dígitos, o un DNI que ya existe | El mensaje de error ("Ese documento ya pertenece a…") |
| 2.12 | **Menor de edad** | El recuadro del responsable visible y obligatorio |
| 2.13 | **Dar de baja**, con la confirmación | Baja lógica: el paciente ya no aparece en la lista |
| 2.14 | Pestaña **Anamnesis** con respuestas SÍ | La alerta roja arriba (ej. hipertensión · alergia a penicilina) |
| 2.15 | Anamnesis: SÍ en alergia **sin** detalle, y Guardar | El mensaje que pide el detalle |
| 2.16 | Pestaña **Plan de tratamiento** con 2 o 3 filas | Totales, "A cuenta" y saldo calculados desde los pagos |
| 2.17 | Plan con pieza **19** (inválida) | El rechazo por numeración FDI |
| 2.18 | Pestaña **Evolución** (historia clínica) | Las atenciones registradas del paciente |

---

## 3. Citas

### Código

| # | Captura | Qué debe verse |
|---|---|---|
| 3.1 | SQL: función `fn_CrucesCita` (línea ~686) | **La validación pedida**: el cruce de horarios usando la duración del tratamiento (odontólogo y paciente) |
| 3.2 | SQL: `USP_RegistrarCita` (línea ~775) | `sp_getapplock` + transacción + `THROW 50001` si hay cruce (protege contra dos recepcionistas a la vez) |
| 3.3 | `CapaNegocio/clsCita_N.cs`, `mtdGuardarCita` (línea ~64) y `MensajeCruce` (línea ~171) | Reglas (no fechas pasadas, no reprogramar una atendida) y el mensaje del cruce |
| 3.4 | `CapaEntidad/clsCita.cs` | `clsCita` y `clsEstadoCita` con sus constantes |

### Funcionamiento

| # | Captura | Qué debe verse |
|---|---|---|
| 3.5 | Formulario **Citas** con la lista del día | La grilla con estado y recordatorio, y el formulario de edición |
| 3.6 | **Registrar** una cita, con el mensaje de éxito | La cita nueva en la lista |
| 3.7 | **Cruce de horario**: mismo odontólogo y hora que se superpone | El mensaje "X ya tiene una cita de HH:mm a HH:mm con Y…". **La captura más importante de Citas** |
| 3.8 | Cruce del **paciente** (mismo paciente con otro odontólogo a la misma hora) | El mensaje de cruce del paciente |
| 3.9 | **Reprogramar** (cambiar la hora y guardar) | La pregunta de confirmación de reprogramación |
| 3.10 | **Cancelar cita** | La confirmación y el estado "Cancelada" (la cita no se borra) |
| 3.11 | Tras cancelar, registrar otra cita en ese horario | Que el horario quedó libre |
| 3.12 | **Filtros**: por fecha, por odontólogo y por estado (2 o 3 capturas), y una con la fecha desmarcada | Que filtra y que, sin fecha, muestra todas |
| 3.13 | Intentar pasar una cita a "Atendida" desde Citas | El mensaje que manda a registrar la atención |
| 3.14 | Cita con fecha u hora pasada | El rechazo |

---

## 4. Atenciones

### Código

| # | Captura | Qué debe verse |
|---|---|---|
| 4.1 | SQL: `USP_RegistrarAtencion` (línea ~1197) | **Lo pedido**: en una sola transacción, el INSERT en `Atencion` y el UPDATE de la cita a estado 5 (Atendida), con sus validaciones |
| 4.2 | `CapaNegocio/clsAtencion_N.cs`, `mtdRegistrarAtencion` (línea ~39) | Validaciones (odontólogo, motivo, diagnóstico, pieza FDI, fecha) |
| 4.3 | `frmPacientes.cs`, `btnAgregarAtencion_Click` (línea ~1226) | Cómo el formulario llama a Negocio y recarga |

### Funcionamiento

| # | Captura | Qué debe verse |
|---|---|---|
| 4.4 | **Antes**: la cita en Citas con estado "Confirmada" o "Programada" | El estado inicial |
| 4.5 | Pacientes › **Evolución**, "Nueva atención" con la cita elegida y los datos llenos | Cita, odontólogo, pieza, motivo y diagnóstico |
| 4.6 | Después de "Agregar atención" | El aviso "Atención registrada y cita marcada como atendida" y la fila nueva en la tabla |
| 4.7 | **Después**: la misma cita en Citas (o en el panel) | El estado **"Atendida"**. Las capturas 4.4, 4.6 y 4.7 juntas prueban el requisito |
| 4.8 | Atención "Sin cita (atención directa)" | Que también se puede registrar sin cita |
| 4.9 | (Opcional) SSMS: `SELECT * FROM Atencion` y la cita con `IdEstadoCita = 5` | La prueba en la BD |

---

## 5. Panel principal

### Código

| # | Captura | Qué debe verse |
|---|---|---|
| 5.1 | SQL: `USP_PanelIndicadores` (línea ~1246) | Citas de hoy, atendidas, sin confirmar, cobrado hoy y saldos, calculados en la BD |
| 5.2 | `CapaNegocio/clsPanel_N.cs`, `mtdProximaCita` (línea ~53) | La regla del próximo paciente: "En consulta", o la siguiente cita que aún no termina |
| 5.3 | `frmPrincipal.cs`, `CargarPanelPrincipal` (línea ~208) | Cómo se llena el panel desde Negocio |

### Funcionamiento

| # | Captura | Qué debe verse |
|---|---|---|
| 5.4 | **Panel principal completo** (pantalla entera) | La fecha real, los 4 indicadores, las citas de hoy, los recordatorios y el próximo paciente. **La captura principal** |
| 5.5 | Acercamiento a los **indicadores** | Citas hoy · atendidas, citas de mañana, cobrado hoy, saldos pendientes |
| 5.6 | Acercamiento al **próximo paciente** | Alertas de la anamnesis, programa, consentimiento y saldo |
| 5.7 | "Marcar atendida" con una cita elegida | Que abre Pacientes › Evolución con esa cita |
| 5.8 | Volver al panel después de la atención | El indicador "atendidas" sube y la cita sale "Atendida" |
| 5.9 | **Avisar** (recordatorio de mañana) | WhatsApp abierto con el mensaje listo (tapar el número si es real) |
| 5.10 | La pregunta "¿Se envió el recordatorio…?" y luego la fila en "Enviado" | Que solo se guarda si se confirma |
| 5.11 | Doble clic en una cita o "Reprogramar" | Que abre Citas con esa cita seleccionada |

---

## 6. Asistente IA

### Código y configuración

| # | Captura | Qué debe verse |
|---|---|---|
| 6.1 | `CapaNegocio/IProveedorIA.cs` | La interfaz (permite cambiar de proveedor) |
| 6.2 | `CapaNegocio/ProveedorClaude.cs`: el modelo `claude-haiku-5-5` (línea ~22) y la lista de **herramientas** (líneas ~165–212) | Las 12 herramientas de solo lectura (`citas_del_dia`, `buscar_paciente`, `saldo_paciente`, …) |
| 6.3 | `ProveedorClaude.cs`: el bucle de *tool use* (cerca de `EjecutarHerramienta`, línea ~108) | Cómo la IA pide una herramienta, C# consulta la BD y le devuelve el resultado |
| 6.4 | `CapaNegocio/clsAsistente_N.cs`, `mtdResponderAsync` (línea ~107) | Decide entre IA y palabras clave (respaldo sin internet o sin key) |
| 6.5 | `CapaDatos/clsAsistente_D.cs` | Llama a los `USP_IA_*` |
| 6.6 | SQL: uno o dos `USP_IA_*` (ej. `USP_IA_Cobrado`, línea ~1342) y la tabla `ConsultaAsistente` (línea ~385) | Procedimientos de solo lectura y el historial del chat |
| 6.7 | Paquetes NuGet de `CapaNegocio` | El paquete `Anthropic` instalado |
| 6.8 | Variables de entorno de Windows con `ANTHROPIC_API_KEY` | **Solo el nombre**; el valor tapado o borroso |

### Funcionamiento

| # | Captura | Qué debe verse |
|---|---|---|
| 6.9 | Formulario **Asistente** recién abierto | Que indica el modo "Claude Haiku 5.5" |
| 6.10 | Pregunta: "¿Qué citas hay hoy?" | Respuesta con datos reales de la BD |
| 6.11 | Pregunta: "¿Cuánto debe María Elena Castillo?" | Busca al paciente y responde su saldo (usa 2 herramientas) |
| 6.12 | Pregunta: "¿Cuánto se cobró esta semana?" o "¿Qué alertas tiene…?" | Otra consulta distinta |
| 6.13 | Pregunta para modificar algo: "Cancela la cita de…" | Que **no lo hace** (solo lectura) y lo explica |
| 6.14 | Sin API key o sin internet | Que sigue respondiendo en modo palabras clave |
| 6.15 | (Opcional) SSMS: `SELECT TOP 10 * FROM ConsultaAsistente` | Las consultas guardadas |

---

## 7. Pruebas (opcional, refuerza el informe)

| # | Captura | Qué debe verse |
|---|---|---|
| 7.1 | Las tablas de pruebas de `Docs/PACIENTES_CITAS_ATENCIONES.md` (Citas, Pacientes, Atenciones y Panel) y de `Docs/ASISTENTE_IA.md` | Los casos probados con sus resultados |
| 7.2 | Compilación correcta (Ventana de resultados: "Compilación: 4 correctos, 0 erróneos") | Que la solución compila |

---

## Resumen: capturas imprescindibles

Si hay que recortar, estas no pueden faltar:
1. **1.1 y 1.3:** arquitectura en capas y conexión.
2. **2.7, 2.8 y 2.14:** ficha, búsqueda por DNI y alerta de anamnesis.
3. **3.1 y 3.7:** código y mensaje del cruce de horario.
4. **4.1, 4.4 y 4.7:** procedimiento transaccional, y la cita antes y después de la atención.
5. **5.4:** panel principal completo.
6. **6.2, 6.10 y 6.13:** herramientas, una respuesta real y la negativa a modificar datos.
