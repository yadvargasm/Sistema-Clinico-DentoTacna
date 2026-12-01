# Pacientes, Citas, Atenciones y Panel principal — registro de trabajo

**Responsable:** Gustavo
**Formularios:** `frmPacientes`, `frmCitas`, `frmPrincipal` (Panel principal)
**Rama:** `integracion-tratamientos`

Este archivo registra, en orden, todo lo que se hace en estos módulos:
qué se decidió, qué archivos se tocaron y cómo se probó.

**Alcance pedido:**
- **Pacientes:** CRUD de datos personales y antecedentes, búsqueda por DNI, nombre o historia, historia clínica y plan de tratamiento.
- **Citas:** registrar, reprogramar, cancelar y filtrar por fecha, odontólogo y estado. Validar que un odontólogo no tenga dos citas a la misma hora.
- **Atenciones:** registrar la atención y que la cita quede como "Atendida".
- **Panel principal:** indicadores (citas de hoy, cobrado y saldos), tabla de citas del día y próximo paciente.

---

## Revisión inicial (30/11/2026)

Los cuatro módulos tenían la interfaz completa, pero **ninguno estaba conectado a la base de datos**:
todo salía de `DatosDemo.cs` y cada "Guardar" solo cambiaba la grilla en memoria.
En las capas no existían clases de Paciente, Cita ni Atención (solo Odontólogo, Tratamiento, Especialidad y Asistente).
El esquema SQL de esas tablas sí estaba bien armado.

### Pacientes (`frmPacientes.cs`)
- CRUD solo en memoria (TODOs en guardar, anamnesis, odontograma y consentimiento).
- Eliminar quitaba la fila; en la BD debe ser baja lógica (`Activo = 0`) porque tiene citas, pagos y atenciones.
- La búsqueda **no buscaba por DNI**: el DNI `45872136` estaba escrito a mano para una sola paciente.
- Al guardar no se validaba el DNI de 8 dígitos (solo en el botón RENIEC).
- El N.° de historia nuevo se calculaba a mano (`519 + ...`); en la BD es la columna calculada `NumeroHistoria`.
- Historia clínica y plan de tratamiento solo tenían datos para HC-00482.

### Citas (`frmCitas.cs`)
- **No existía la validación** de que un odontólogo no tenga dos citas a la misma hora (solo un TODO).
- No había "Reprogramar" ni "Cancelar"; "Eliminar" borraba la cita.
- El filtro siempre exigía una fecha.
- La cita nueva quedaba sin teléfono y con un N.° inventado (`10230 + ...`).
- Paciente y odontólogo se elegían comparando texto (primera palabra / último apellido).

### Atenciones
- Registrar una atención (pestaña Evolución de Pacientes) **no cambiaba la cita a "Atendida"**, y el doctor estaba escrito a mano.
- "Marcar atendida" del panel cambiaba el estado pero no registraba la atención.

### Panel principal (`frmPrincipal.cs`)
- "Cobrado hoy" (S/ 2 860.00) y "Saldos pendientes" (S/ 4 315.00) eran textos fijos del Designer.
- "Próximo paciente" también era fijo.
- La fecha de hoy era `DatosDemo.Hoy` (22/11/2026); "Actualizar" no hacía nada.

### Orden acordado
1. Citas (con la validación de horario). ← **hecho**
2. Pacientes. ← **hecho**
3. Atenciones (registrar y marcar la cita como Atendida en una sola operación). ← **hecho**
4. Panel principal y eliminar `DatosDemo`. ← **hecho** (`DatosDemo` queda solo con lo que usan Login, Mantenimiento y Pagos)

---

## Citas — Bitácora (30/11/2026)

### Decisiones

| Tema | Decisión | Por qué |
|---|---|---|
| Qué es un cruce | Se superponen los horarios **usando la duración del tratamiento**, no solo la misma hora | Una endodoncia de 90 min a las 09:00 ocupa al doctor hasta las 10:30 |
| A quién se valida | Al **odontólogo** y también al **paciente** | Un paciente no puede estar en dos citas a la vez con distintos doctores |
| Canceladas | No cuentan (`EstadoCita.OcupaHorario = 0`) | Una cita cancelada libera el horario |
| Dónde se valida | En la Capa de Negocio (mensaje claro) **y otra vez en la BD** al guardar | Si dos recepcionistas reservan el mismo horario a la vez, solo una lo consigue |
| Cancelar | No se borra: pasa a estado "Cancelada" | La cita queda en el historial |
| Reprogramar | Editar fecha u hora y Guardar (pide confirmación) | El recordatorio vuelve a "Pendiente" |

### Paso 1. Procedimientos en `BaseDatos/DentoTacnaDB.sql` (sección 11, "Citas")

| Objeto | Qué hace |
|---|---|
| `fn_CrucesCita` | Función que devuelve las citas que se superponen con un horario propuesto (mismo odontólogo o mismo paciente, sin canceladas, excluyendo la cita que se edita) |
| `USP_ListarCitas` | Lista desde `vw_Citas` con filtros opcionales de fecha, odontólogo y estado (`NULL` = sin filtrar) |
| `USP_ListarEstadosCita` | Estados en orden, con `OcupaHorario` |
| `USP_ListarPacientesActivos` | Pacientes activos para el combo de la cita |
| `USP_BuscarCruceCita` | Primer cruce encontrado (para armar el mensaje) |
| `USP_RegistrarCita` | Inserta la cita; antes vuelve a validar el cruce con un candado (`sp_getapplock`) y lanza el error `50001` si hay cruce |
| `USP_ActualizarCita` | Igual que registrar; si cambia la fecha u hora borra `FechaRecordatorio`. Error `50002` si se reprograma una cita Atendida |
| `USP_CancelarCita` | Pasa la cita a Cancelada (error `50002` si ya fue atendida) |

Los procedimientos ya están aplicados en la LocalDB. **El equipo debe ejecutar esa parte del script en su base.**

### Paso 2. Capas

| Capa | Archivo | Contenido |
|---|---|---|
| Entidad | `CapaEntidad/clsCita.cs` | `clsCita` (con la propiedad `Inicio` = fecha + hora) y `clsEstadoCita` (constantes Programada = 1, Atendida = 5, Cancelada = 6) |
| Entidad | `CapaEntidad/clsPaciente.cs` | Solo lo que usa Citas por ahora; se completará en Pacientes |
| Datos | `CapaDatos/clsCita_D.cs`, `clsPaciente_D.cs` | Solo ejecutan los procedimientos |
| Negocio | `CapaNegocio/clsCita_N.cs` | Validaciones, mensaje de cruce, reprogramación y cancelación |
| Negocio | `CapaNegocio/clsPaciente_N.cs` | Lista de pacientes activos |

También se agregó `ToString()` a `clsOdontologo` y `clsTratamiento` para mostrarlos en los combos.

Reglas de `clsCita_N.mtdGuardarCita`:
- paciente, odontólogo, tratamiento y estado obligatorios; pieza ≤ 10 y observaciones ≤ 500 caracteres;
- una cita nueva no puede crearse como Atendida ni Cancelada;
- no se puede agendar ni reprogramar a una fecha u hora que ya pasó;
- una cita atendida no se puede reprogramar;
- mensaje de cruce, por ejemplo: *"Martín Quispe Rojas ya tiene una cita de 09:00 a 10:30 con María Elena Castillo Ugarte (cita N.° 10008). Elija otra hora u otro odontólogo."*;
- si la BD rechaza el guardado (errores `50000+`), se muestra su mensaje.

### Paso 3. Formulario `frmCitas.cs`
- Ya no usa `DatosDemo`: los combos y la grilla se llenan desde la Capa de Negocio.
- Cada fila guarda su `clsCita` en `Tag`; los combos se eligen por Id, no por texto.
- Filtro de fecha con casilla: **sin marcar = todas las fechas**.
- El botón "Eliminar" ahora dice **"Cancelar cita"** (`frmCitas.Designer.cs`) y se desactiva en citas atendidas o canceladas.
- Al cambiar la fecha u hora de una cita existente pregunta "¿Reprogramar la cita N.° ... del ... al ...?".
- Después de guardar, ajusta los filtros para que la cita guardada quede a la vista.
- Si la BD no responde, muestra el mismo mensaje de error que Mantenimiento.

### Paso 4. Pruebas
1. **Función de cruces en SQL** (con las citas existentes del 27/11): cruce del odontólogo, cruce del paciente,
   horario libre justo después de otra cita, cita cancelada que no bloquea y la misma cita al editarla.
   `USP_RegistrarCita` rechazó un cruce con el error 50001.
2. **Compilación:** la solución compila sin errores.
3. **Capa de Negocio contra la LocalDB** (programa de consola con las DLL y la `.exe.config` de la app), 11 casos para el 15/12/2026:

| # | Caso | Resultado |
|---|---|---|
| 1 | Nueva 09:00, endodoncia de 90 min | Registrada |
| 2 | Mismo doctor 10:00, otro paciente | Rechazada: cruce con la de 09:00–10:30 |
| 3 | Mismo doctor 10:30 | Registrada |
| 4 | Otro doctor 09:15, mismo paciente | Rechazada: el paciente ya tiene cita |
| 5 | Otro doctor 09:00, otro paciente | Registrada |
| 6 | Fecha pasada | Rechazada |
| 7 | Reprogramar la 3 a 09:30 | Rechazada: cruce |
| 8 | Reprogramar la 3 a 11:00 | Reprogramada |
| 9 | Nueva como "Atendida" | Rechazada |
| 10 | Cancelar la 1 | Cancelada |
| 11 | Mismo doctor 09:00 después de cancelar | Registrada (el horario quedó libre) |

   Al final se borraron las citas de prueba y se reinició el contador de `Cita` en 10007.

**No probado todavía:** la pantalla de Citas dentro de la app.

---

## Pacientes — Bitácora (30/11/2026)

### Decisiones

| Tema | Decisión | Por qué |
|---|---|---|
| Eliminar | **Baja lógica** (`Activo = 0`), el botón pregunta "¿Dar de baja…?" | El paciente tiene citas, atenciones y pagos que deben conservarse |
| Documento repetido | Se avisa con el nombre y la historia del dueño, **aunque esté dado de baja** | La restricción `UQ_Paciente_Documento` también cuenta a los inactivos |
| N.° de historia | Lo genera la BD (`NumeroHistoria`) y se muestra al registrar | Antes se inventaba con `519 + ...` |
| Fecha de nacimiento | Opcional: casilla del selector sin marcar = desconocida (edad "—") | En la BD es `NULL` para los pacientes antiguos |
| Menores de edad | Si tiene menos de 18 años, responsable y su DNI (8 dígitos) son obligatorios; en adultos no se guardan | Igual a la ficha física |
| Anamnesis | Preguntas leídas de `dbo.PreguntaAnamnesis`; se guardan las 12 respuestas (SÍ y NO) y "Otros" en **una transacción** | Si falla una, no queda la anamnesis a medias |
| Detalle obligatorio | Si responde SÍ a "¿Alergia…?" o "¿Toma medicamentos?" debe indicar cuál | Es la alerta más importante para el odontólogo |
| Plan | Agregar una fila usa el plan activo; si el paciente no tiene, lo crea | `PlanTratamiento` es la cabecera, `PlanTratamientoDetalle` las filas |
| Abonar / "A cuenta" | **Se registran en Pagos**, no en Pacientes (el botón explica eso y muestra el saldo) | Un pago necesita método, N.° de operación y recibo (`dbo.Pago`) |
| Paciente nuevo | Solo la pestaña "Datos" hasta guardar | La anamnesis y el plan necesitan el Id del paciente |
| Fuera de alcance | Odontograma, consentimiento e imágenes siguen sin guardarse (se limpian al cambiar de paciente) | No están en lo pedido para este módulo |

### Paso 1. Procedimientos en `BaseDatos/DentoTacnaDB.sql` (sección 11, "Pacientes")

| Procedimiento | Qué hace |
|---|---|
| `USP_ListarTiposDocumento`, `USP_ListarProgramas` | Combos de tipo de documento y programa |
| `USP_BuscarPacientes` | Busca por N.° de historia, documento o nombre (nombres + apellidos o al revés), filtro opcional de programa; solo activos |
| `USP_ObtenerPaciente` | La ficha completa, con programa y odontólogo de la anamnesis |
| `USP_BuscarDocumentoPaciente` | Quién usa ya ese documento (excluye al que se edita) |
| `USP_RegistrarPaciente` | Inserta y devuelve el Id y el N.° de historia |
| `USP_ActualizarPaciente` | Actualiza; si cambia el documento borra la verificación RENIEC anterior |
| `USP_DesactivarPaciente` | Baja lógica |
| `USP_ListarPreguntasAnamnesis`, `USP_ListarAnamnesisPaciente` | Preguntas activas y respuestas del paciente |
| `USP_GuardarRespuestaAnamnesis` | Inserta o reemplaza una respuesta |
| `USP_ActualizarAnamnesisPaciente` | Texto "Otros" y fecha de la última actualización |
| `USP_ListarAtencionesPaciente` | Historia clínica (pestaña Evolución) desde `vw_Atenciones` |
| `USP_ObtenerPlanActivo`, `USP_ListarPlanPaciente` | Cabecera del plan y filas con "A cuenta" y "Saldo" desde `vw_PlanSaldo` |
| `USP_AgregarDetallePlan` | En una transacción: busca el plan activo (o lo crea), guarda la descripción y agrega la fila |

También se agregó `SET QUOTED_IDENTIFIER ON` antes de la parte de Citas y Pacientes (ver Paso 4).

### Paso 2. Capas

| Capa | Archivo | Contenido |
|---|---|---|
| Entidad | `CapaEntidad/clsPaciente.cs` | `clsPaciente` completo (con `Edad()`, `NombreCompleto`, `ApellidosNombres`), `clsTipoDocumento`, `clsPrograma` |
| Entidad | `CapaEntidad/clsAnamnesis.cs` | `clsPreguntaAnamnesis`, `clsRespuestaAnamnesis` |
| Entidad | `CapaEntidad/clsAtencion.cs` | Una atención de la historia clínica (la usará también el paso de Atenciones) |
| Entidad | `CapaEntidad/clsPlanDetalle.cs` | Una fila del plan con total, a cuenta y saldo |
| Datos | `CapaDatos/clsPaciente_D.cs` | Solo ejecuta procedimientos; la anamnesis se guarda con `SqlTransaction` |
| Negocio | `CapaNegocio/clsPaciente_N.cs` | Validaciones, documento repetido, anamnesis, texto de alertas, plan y numeración FDI |

Validaciones de `mtdGuardarPaciente`: DNI de 8 dígitos (otros documentos: letras, números, `.` y `-`, máximo 12);
nombres y apellidos obligatorios (máx. 60); nacimiento no futuro; sexo obligatorio; teléfono obligatorio
(números, espacios, `+` y `-`, al menos 6 dígitos); correo con `@` y `.`; domicilio ≤ 200; motivo ≤ 300; programa obligatorio;
responsable y su DNI si es menor de edad.
Plan: tratamiento obligatorio, total mayor que cero, pieza dental válida en numeración FDI
(11–18, 21–28, 31–38, 41–48 y temporales 51–55, 61–65, 71–75, 81–85).

### Paso 3. Formulario `frmPacientes.cs`
- Ya no usa `DatosDemo` ni el paciente de ejemplo "HC-00482": todo viene de la Capa de Negocio.
- La búsqueda (botón, Enter o la barra superior del panel) consulta la BD; el filtro de programa recarga la lista.
- Al seleccionar un paciente se cargan ficha, anamnesis, plan e historia clínica.
- Alertas rojas de la anamnesis: el texto lo arma `clsPaciente_N.mtdTextoAlertas` con `TextoAlerta` de la BD.
- Si después de guardar los filtros ocultan al paciente, se quitan para mostrarlo.
- "Agregar atención" muestra que se conecta en el paso de Atenciones (antes agregaba una fila que no se guardaba).
- `frmPacientes.Designer.cs`: el texto inicial de la última anamnesis ahora dice "Sin registrar".

### Paso 4. Problema encontrado: `QUOTED_IDENTIFIER`
Al registrar el primer paciente, SQL Server respondió:
*"INSERT failed because the following SET options have incorrect settings: 'QUOTED_IDENTIFIER'"*.
- **Causa:** los procedimientos se habían creado con `sqlcmd` sin `-I`, que usa `QUOTED_IDENTIFIER OFF`.
  Un procedimiento guarda esa opción al crearse, y `Paciente` tiene una columna calculada `PERSISTED` (`NumeroHistoria`)
  que exige `ON` para insertar.
- **Solución:** se volvieron a crear los procedimientos de Citas y Pacientes con `sqlcmd -I`
  (ningún objeto de la BD quedó con `OFF`) y se agregó `SET QUOTED_IDENTIFIER ON` en el script.
  En SSMS no pasa porque ya usa `ON`.

También: LocalDB quedó "huérfano" (el proceso corría pero `sqllocaldb info` decía *Detenido* y la app no conectaba).
Se apagó con `SHUTDOWN` por su canalización y se volvió a iniciar con `sqllocaldb start MSSQLLocalDB`.

### Paso 5. Pruebas
1. **Búsquedas en SQL y en la Capa de Negocio:** "castillo" → 2 pacientes; "4587" (parte del DNI) → 1; "hc-00004" → 1;
   programa Implantes → 1; sin filtros → 4.
2. **Compilación:** la solución compila sin errores.
3. **Capa de Negocio contra la LocalDB** (programa de consola con las DLL y la `.exe.config` de la app):

| # | Caso | Resultado |
|---|---|---|
| 1 | DNI de 7 dígitos | Rechazado |
| 2 | DNI de María Elena (45872136) | Rechazado: "Ese documento ya pertenece a María Elena Castillo Ugarte (HC-00001)." |
| 3 | Menor de edad sin responsable | Rechazado |
| 4 | Sin sexo | Rechazado |
| 5 | Correo "lucia" | Rechazado |
| 6 | Adulto válido con responsable escrito | Registrado como HC-00005; el responsable no se guardó (es adulto) |
| 7 | Cambiar teléfono chileno y programa | Actualizado; se encuentra buscando "HC-00005" |
| 8 | Anamnesis: alergia SÍ sin detalle | Rechazada: "Indique el detalle de: ¿Alergia a algún medicamento?" |
| 9 | Anamnesis válida + "Asma leve" | 12 respuestas guardadas; detalle de una pregunta NO descartado; alerta: "hipertensión arterial · alergia a medicamento (Penicilina) · Asma leve" |
| 10 | Plan con pieza 19 | Rechazado (no existe en FDI) |
| 11 | Plan con total 0 | Rechazado |
| 12 | Plan válido | Creó el plan y la fila (saldo = total) |
| 13 | Segunda fila sin fecha ni doctor | Misma cabecera; descripción del plan actualizada |
| 14 | Dar de baja | Ya no aparece en la búsqueda |
| 15 | Registrar otra vez el mismo DNI | Rechazado: "…que está dado de baja." |

   Al final se borró el paciente de prueba con su anamnesis y su plan, y se reiniciaron los contadores.

**No probado todavía:** la pantalla de Pacientes dentro de la app.

---

## Atenciones — Bitácora (30/11/2026)

### Decisiones
- **Atención y cita juntas:** un solo procedimiento guarda la atención y deja la cita como Atendida
  dentro de una transacción. Si algo falla, no se guarda ninguna de las dos.
- **"Atendida" solo se pone al registrar la atención.** En Citas ya no se puede cambiar el estado a Atendida
  editando la cita (Negocio lo rechaza y dice dónde hacerlo). Así nunca hay una cita atendida sin su atención en la historia clínica.
- **Atención sin cita:** se permite (urgencias o pacientes sin cita previa). Se elige "Sin cita (atención directa)" y no cambia ninguna cita.
- **Qué citas se pueden atender:** las del paciente que no estén atendidas ni canceladas, de hoy o de días anteriores,
  y que no tengan una atención registrada. Una cita futura no se puede atender.
- **Fecha de la atención:** si viene de una cita, la fecha de la cita (permite registrar después una atención de ayer).
  Sin cita, la fecha de hoy.
- **Odontólogo real:** se elige en un combo (es obligatorio en la tabla). Al elegir la cita se propone su odontólogo,
  su pieza y, como motivo, su tratamiento; se pueden corregir antes de guardar.

### Paso 1. Procedimientos en `BaseDatos/DentoTacnaDB.sql` (sección 11, "Atenciones")
- `USP_ListarCitasPorAtender(@IdPaciente, @Hasta)`: citas pendientes de atención del paciente, la más reciente primero.
- `USP_RegistrarAtencion(...)`, con `@IdAtencion OUTPUT`. Si recibe `@IdCita`, bloquea la cita (`UPDLOCK, HOLDLOCK`) y valida:
  - **50003:** la cita ya no existe.
  - **50002:** es de otro paciente, está cancelada, ya tiene atención o es de una fecha posterior a la atención.

  Luego inserta en `dbo.Atencion` y pone la cita en estado 5 (Atendida). Todo con `SET XACT_ABORT ON` y una transacción.

### Paso 2. Capas
- **CapaDatos/`clsAtencion_D.cs`** (nuevo): `mtdListarCitasPorAtender` y `mtdRegistrarAtencion`.
- **CapaNegocio/`clsAtencion_N.cs`** (nuevo):
  - `mtdListarCitasPorAtender(idPaciente)`: devuelve `clsCita`.
  - `mtdRegistrarAtencion(a, out mensaje)` valida:
    - paciente, odontólogo, motivo y diagnóstico obligatorios;
    - largos de 200, 300 y 1000 caracteres;
    - pieza FDI;
    - que la fecha no sea futura.

    Los errores 50000+ de la BD se devuelven como mensaje.
- **CapaNegocio/`clsCita_N.cs`:** nueva regla: una cita existente no puede pasar a Atendida desde el formulario de Citas.
- Las dos clases nuevas se agregaron a sus `.csproj`.

### Paso 3. Formulario `frmPacientes`
- **Designer:** en el recuadro "Nueva atención" se agregó una fila con "Cita que se atiende", "Odontólogo *" y "Pieza".
  Motivo, diagnóstico y procedimiento bajaron una fila. La tabla de evolución quedó 30 px más baja para que todo entre en la pestaña.
- **Al abrir un paciente** se llenan las citas pendientes. Queda elegida la de hoy si hay; si no, "Sin cita".
- **"Agregar atención"** guarda en la BD. Luego recarga la evolución y las citas pendientes y avisa
  "Atención registrada y cita marcada como atendida".
- **Nuevo constructor `frmPacientes(idPaciente, idCita)`:** abre la ficha en la pestaña Evolución con la cita ya elegida.
  Lo usará "Marcar atendida" del panel principal en el siguiente paso.

### Paso 4. Problema encontrado: tildes rotas en los mensajes de la BD
Los mensajes de `THROW` salían como "atenciÃ³n".
- **Causa:** `sqlcmd` leyó el `.sql` (UTF-8 sin BOM) con la página de códigos de Windows.
- **Solución:** se volvieron a crear los procedimientos con `sqlcmd -I -f 65001`. Ya no queda ningún objeto de la BD con "Ã" en su definición.
- **Para el equipo:** ejecutar el script en SSMS, o con `sqlcmd -I -f 65001 -i DentoTacnaDB.sql`.

### Paso 5. Pruebas
1. **Compilación:** la solución compila sin errores.
2. **Capa de Negocio contra la LocalDB**, con 5 citas de prueba creadas para el caso:
   - A: ayer, confirmada.
   - B: de otro paciente.
   - C: cancelada.
   - D: dentro de 5 días.
   - E: ayer, programada.

| # | Caso | Resultado |
|---|---|---|
| 1 | Citas por atender del paciente 1 | A, E, 10004 y 10001; no aparecen C (cancelada) ni D (futura) |
| 2 | Sin odontólogo | Rechazado |
| 3 | Motivo en blanco | Rechazado |
| 4 | Pieza 99 | Rechazado (no es FDI) |
| 5 | Fecha de mañana sin cita | Rechazado |
| 6 | Atención de la cita A | Registrada; la cita A quedó en estado 5 (Atendida) |
| 7 | Otra atención para la cita A | Rechazado: "Esa cita ya tiene una atención registrada." |
| 8 | Cita B (de otro paciente) | Rechazado: "La cita pertenece a otro paciente." |
| 9 | Cita C (cancelada) | Rechazado: "La cita está cancelada; no se puede atender." |
| 10 | Cita D (futura) con fecha de hoy | Rechazado: "La cita es de una fecha posterior a la atención." |
| 11 | Odontólogo inexistente con la cita E (falla la FK) | Error de la BD; la cita E siguió Programada y no se guardó ninguna atención (la transacción se deshizo) |
| 12 | Atención sin cita | Registrada |
| 13 | Lista de pendientes después de atender A | A ya no aparece |
| 14 | Evolución del paciente 1 | Muestra las dos atenciones nuevas y las dos anteriores |
| 15 | En Citas, pasar E a Atendida editándola | Rechazado: indica registrar la atención en Pacientes › Evolución |

   Al final se borraron las citas y atenciones de prueba y se reiniciaron los contadores
   (`Atencion` en 2 y `Cita` en 10008). La cita 10008 ya existía y no se tocó.

**No probado todavía:** la pestaña Evolución dentro de la app.

---

## Panel principal — Bitácora (30/11/2026)

### Revisión antes de empezar
- Todo el panel salía de `DatosDemo`:
  - la fecha (22/11/2026 fija);
  - las citas de hoy y los recordatorios de mañana;
  - los cuatro indicadores; "Cobrado hoy" y "Saldos" eran textos del Designer;
  - el próximo paciente (María Elena, fijo).
- "Actualizar" no hacía nada.
- "Marcar atendida" solo cambiaba el texto de la grilla.
- "Reprogramar", el doble clic y "Abrir ficha" abrían el formulario vacío, sin la cita ni el paciente elegido.
- "Avisar" marcaba "Enviado" solo en memoria, aunque WhatsApp no llegara a abrirse.
- `DatosDemo` **no se puede borrar entero**: lo siguen usando `frmLogin` (usuarios), `frmMantenimiento` (roles, odontólogos, usuarios)
  y `frmPagos` (métodos, saldos y pagos), que son módulos de otros integrantes.

### Decisiones
- **Fecha real:** `DateTime.Today` en el título, la barra de estado y todas las consultas.
- **Citas de hoy:**
  - salen de `USP_ListarCitas`, el mismo procedimiento de Citas;
  - solo las que tienen "Mostrar en el panel" y no están canceladas.
- **Recordatorios de mañana:** las citas de mañana no canceladas que tienen "Recordar un día antes".
- **Indicadores:** un procedimiento nuevo los calcula todos en la BD:
  - citas de hoy, atendidas y sin confirmar;
  - citas de mañana y recordatorios pendientes;
  - cobrado hoy, como suma de `vw_Pagos`;
  - saldos pendientes, como suma de `vw_SaldoPaciente`.
- **Próximo paciente:**
  - Si hay una cita "En consulta", es esa.
  - Si no, la primera cita de hoy que no esté atendida ni cancelada y que todavía no haya terminado (hora + duración del tratamiento).
  - Se muestran sus alertas de anamnesis, programa, saldo y el estado del último consentimiento.
  - Si no queda nadie, el recuadro dice "No hay más pacientes hoy".
- **Marcar atendida:** abre la ficha del paciente en Evolución con la cita ya elegida, porque la atención exige diagnóstico.
  Así se respeta la regla de Atenciones: nunca hay una cita atendida sin su atención.
- **Reprogramar y doble clic:** abren Citas en la fecha de esa cita y con esa cita seleccionada.
- **Abrir ficha:** abre Pacientes con ese paciente.
- **Avisar:**
  1. Valida el teléfono (al menos 9 dígitos).
  2. Abre WhatsApp.
  3. Pregunta "¿Se envió el mensaje?". Solo si la respuesta es Sí, guarda `FechaRecordatorio` en la BD.
- **Volver al panel** (botón Inicio o "Actualizar") recarga los datos, así se ven los cambios hechos en otros módulos.

### Paso 1. Procedimientos en `BaseDatos/DentoTacnaDB.sql` (sección 11, "Panel principal")
- `USP_PanelIndicadores(@Hoy)` devuelve una fila con:
  - `CitasHoy`, `Atendidas` y `SinConfirmar`;
  - `CitasManana` y `RecordatoriosPendientes`;
  - `CobradoHoy` y `SaldosPendientes`.
- `USP_ResumenPacientePanel(@IdPaciente)` devuelve `Alertas` (de `vw_AlertasPaciente`), `Saldo` (de `vw_SaldoPaciente`)
  y `ConsentimientoFirmado` del último consentimiento. Este último es NULL si no tiene ninguno.
- `USP_MarcarRecordatorioEnviado(@IdCita)` pone `FechaRecordatorio = SYSDATETIME()` solo si estaba pendiente y la cita no está cancelada.
  Devuelve `Marcadas` (1 o 0).
- Se aplicaron a la LocalDB con `sqlcmd -I -f 65001`.
- Prueba rápida en SQL:
  - el 27/11 da 4 citas, 1 atendida, 2 sin confirmar, 3 para el día siguiente con 2 recordatorios pendientes,
    S/ 2 050.00 cobrados y S/ 3 065.00 de saldos;
  - hoy (30/11) no hay citas en la BD; la única de mañana es la 10008;
  - resumen del paciente 1: "hipertensión arterial · alergia a medicamento (Penicilina)", saldo S/ 1 065.00 y sin consentimiento.

### Paso 2. Capas
- **CapaEntidad/`clsPanel.cs`** (nuevo): `clsIndicadoresPanel` y `clsResumenPaciente`.
  En el resumen, `consentimientoFirmado` es `bool?`: null significa que no tiene consentimiento.
- **CapaDatos/`clsPanel_D.cs`** (nuevo): `mtdIndicadores`, `mtdResumenPaciente`, `mtdMarcarRecordatorioEnviado`.
- **CapaNegocio/`clsPanel_N.cs`** (nuevo):
  - `mtdIndicadores(hoy)`.
  - `mtdCitasDelDia(fecha)` y `mtdRecordatorios(hoy)`: reutilizan `clsCita_N.mtdListarCitas` con los filtros del panel.
  - `mtdProximaCita(citas, ahora)`: la regla de "Próximo paciente". Es `static` para poder probarla sin BD.
  - `mtdResumenPaciente(id)`.
  - `mtdNumeroWhatsApp(telefono)`: solo dígitos; agrega 51 si no empieza con "+"; devuelve null si hay menos de 9 dígitos.
  - `mtdMensajeRecordatorio(cita)`: ahora incluye el nombre, la fecha, el tratamiento y el odontólogo.
  - `mtdMarcarRecordatorioEnviado(idCita, out mensaje)`.
- Las tres clases se agregaron a sus `.csproj`.

### Paso 3. Formularios
- **`frmPrincipal.cs`:** la parte del panel se reescribió.
  - `CargarPanelPrincipal()` lee todo de la BD y guarda la `clsCita` en el `Tag` de cada fila.
    Al recargar, se conserva la cita elegida; si no había, se elige la del próximo paciente.
  - Si la BD no responde, avisa y la barra de estado dice "Sin conexión a la base de datos".
  - `MostrarIndicadores`: textos en singular o plural, y "hoy no hay citas registradas" cuando no hay ninguna.
  - `MostrarProximoPaciente`:
    - edad calculada, alertas (anamnesis + "Otros"), programa y consentimiento con su color de etiqueta;
    - saldo en rojo, o "Sin saldo" en verde;
    - si no queda nadie, oculta los datos y dice "No hay más pacientes hoy";
    - si la cita está "En consulta", el título cambia a "En consulta".
  - "Marcar atendida", "Reprogramar", doble clic, "Abrir ficha" y "Avisar" funcionan como se decidió arriba.
    "Cobrar" sigue abriendo Pagos sin el paciente, porque Pagos es de otro integrante.
- **`frmCitas.cs`:** nuevo constructor `frmCitas(fecha, idCita)`.
- **`frmPacientes.cs`:** `frmPacientes(idPaciente, 0)` abre solo la ficha. Con una cita, va a Evolución.

### Paso 4. `DatosDemo.cs`
No se borra el archivo: Login, Mantenimiento y Pagos todavía lo usan.
- **Se quitaron** los datos de estos módulos que ya no usa nadie:
  - `Hoy`, `Pacientes`, `CitasHoy`, `RecordatoriosManana`, `Citas`, `Evolucion`, `Anamnesis`;
  - `EstadosCita`, `Programas`, `OdontologosCorto`, `OdontologosCop`.
- **Se dejaron** `Odontologos`, `Especialidades` y `Tratamientos`. Tampoco se usan, pero son de Mantenimiento: lo decide su responsable.
- Se actualizó el comentario de la clase para indicar qué módulos la siguen usando.
- La solución compila sin errores.

### Paso 5. Pruebas
Capa de Negocio contra la LocalDB, con un programa de consola. Como hoy (30/11) no hay citas en la BD, el día probado es el 27/11, que sí tiene datos.

| # | Caso | Resultado |
|---|---|---|
| 1 | Indicadores del 27/11 | 4 citas, 1 atendida, 2 sin confirmar; 3 mañana con 2 recordatorios pendientes; S/ 2 050.00 cobrado; S/ 3 065.00 de saldos |
| 2 | Indicadores de hoy (30/11) | 0 citas; 1 mañana (la 10008) con su recordatorio pendiente; S/ 0.00 cobrado |
| 3 | Citas del 27/11 en el panel | 10000, 10001, 10002 y 10003, ordenadas por hora y con su duración |
| 4 | Recordatorios para el 28/11 | 10004 (enviado), 10005 y 10006 (pendientes); la 10007 cancelada no aparece |
| 5 | Próximo paciente a las 08:00 / 16:20 / 17:50 / 23:00 | 10001 / 10001 (aún en su horario de 45 min) / 10003 (la 10002 ya terminó) / nadie |
| 6 | Si la 10003 está "En consulta" (08:00) | Se elige la 10003 aunque la 10001 sea antes |
| 7 | Teléfonos para WhatsApp | "952 410 337" → 51952410337; "+56 9 8123 4567" → 56981234567; "052-41" y vacío → inválidos |
| 8 | Resumen del paciente 1 / paciente 2 | Alertas de hipertensión y penicilina, saldo S/ 1 065.00, sin consentimiento / sin alertas ni saldo |
| 9 | Marcar el recordatorio de la 10008 | Guardado |
| 10 | Marcarlo otra vez | Rechazado: "ya figuraba como enviado…" |
| 11 | Marcar la cita cancelada 10007 | Rechazado |
| 12 | Texto del mensaje | "Hola, María Elena Castillo Ugarte. Le recordamos su cita en DentoTacna mañana 01/12 a las 10:00 (Limpieza y profilaxis con Martín Quispe Rojas). Responda SÍ para confirmar." |

Al final se devolvió `FechaRecordatorio` de la cita 10008 a NULL. La BD quedó igual que antes de las pruebas.

**No probado todavía:** el panel dentro de la app. Hoy se verá casi vacío porque no hay citas del 30/11:
para verlo con datos, hay que crear en Citas algunas citas para hoy y para mañana.

---

## Panel principal — Recordatorios por WhatsApp (botón "Avisar")

**Existe desde:** commit `ea1491f` (22/11/2026). Esta sección describe cómo funcionaba; los cambios del 30/11 están en "Límites que tenía".

### Qué hace
En la tabla "Recordatorios de citas de mañana", cada cita con recordatorio **Pendiente** muestra un botón **Avisar**.
Al pulsarlo se abre el navegador en WhatsApp con el número del paciente y el mensaje ya escrito:

> Hola, le recordamos su cita en DentoTacna mañana a las 16:00. Responda SÍ para confirmar.

La recepcionista elige **Abrir aplicación** o **Continuar en WhatsApp Web** y pulsa **Enviar**.
El sistema **no envía el mensaje solo**: lo deja listo.

### Cómo funciona
No usa ninguna API de pago ni cuenta de WhatsApp Business. Usa el enlace público de "clic para chatear":

```
https://wa.me/<número con código de país>?text=<mensaje codificado>
```

`wa.me` redirige a `api.whatsapp.com/send/?phone=...&text=...`, que es la página que se ve en el navegador.

| Parte de `frmPrincipal.cs` | Qué hace |
|---|---|
| `PrepararTablas()` | Registra `PintarBotonAvisar` y pone el cursor de mano sobre el botón |
| `CargarPanelPrincipal()` | Pone "Avisar" solo en las filas con recordatorio "Pendiente" |
| `PintarBotonAvisar()` | Dibuja el botón blanco redondeado con punto verde (`CellPainting`) |
| `dgvRecordatorios_CellClick()` | Lee hora, teléfono y paciente, arma el mensaje y llama a `AbrirWhatsApp` |
| `AbrirWhatsApp(telefono, mensaje)` | Arma la URL y la abre con `Process.Start(url)` |

`AbrirWhatsApp` paso a paso:
1. Deja solo los dígitos: `"998 230 441"` → `"998230441"`.
2. Si el número **no** empieza con `+`, antepone `51` (Perú): `51998230441`.
   Si empieza con `+` (ej. `+56 9 8123 4567`, Chile) ya trae su código: `56981234567`.
3. Codifica el mensaje con `Uri.EscapeDataString`.
4. Abre `https://wa.me/51998230441?text=Hola%2C%20le%20recordamos...` en el navegador predeterminado.
5. Si Windows no tiene navegador, el error se ignora.

Después marca la fila como **"Enviado"**, quita el botón, recalcula los indicadores
("Citas mañana · N por recordar", el texto del día y el número rojo de la campana) y muestra un aviso.

### Límites que tenía (hasta el 30/11/2026)
- Los recordatorios salían de `DatosDemo.RecordatoriosManana`, no de la BD.
- "Enviado" no se guardaba: al reabrir el panel volvía a "Pendiente".
- Se marcaba "Enviado" al abrir el enlace, aunque no se pulsara Enviar en WhatsApp.

Los tres se corrigieron en "Panel principal — Bitácora" (más arriba):
- los recordatorios se leen de la BD;
- se valida el teléfono;
- se pregunta "¿Se envió el recordatorio…?" y solo con un Sí se guarda `FechaRecordatorio` mediante `USP_MarcarRecordatorioEnviado`.

`AbrirWhatsApp` pasó a `clsPanel_N.mtdNumeroWhatsApp` y `mtdMensajeRecordatorio`. Si WhatsApp no se puede abrir, ahora avisa en vez de ignorar el error.

### Límites que siguen
- La respuesta "SÍ" del paciente no se lee; confirmar sigue siendo manual.
- El envío automático requeriría la API de WhatsApp Business (cuenta verificada, plantillas y costo por mensaje).

---

## Corrección 01/12/2026 — citas atendidas y cancelación

Hallado en la revisión del commit `983fae9`.

**Problema 1.** En Citas se podía elegir una cita *Atendida*, cambiarle el estado (a Cancelada, Programada…) o el paciente, odontólogo o tratamiento, y guardar. Solo se impedía pasar una cita *a* Atendida y reprogramarla. Así se saltaba la regla "una cita atendida no se puede cancelar" y la atención quedaba en la historia clínica con una cita cancelada o de otro paciente (que además ya no volvía a "por atender").

- `clsCita_N.Validar`: si la cita original está Atendida, rechaza cambiar el estado y cambiar paciente, odontólogo o tratamiento. Observaciones y avisos sí se pueden editar.
- `USP_ActualizarCita`: la misma regla en la BD y, además, rechaza poner el estado 5 (Atendida) a mano; ese estado solo lo pone `USP_RegistrarAtencion`.

**Problema 2.** `USP_CancelarCita` revisaba el estado y después actualizaba, por separado. Si otro usuario registraba la atención entre ambos pasos, la cita quedaba Cancelada con atención. Ahora la condición va en el mismo `UPDATE` (`IdEstadoCita NOT IN (5, 6)`) y, si no se actualizó nada, devuelve el motivo (no existe, atendida o ya cancelada).

**Al equipo:** volver a ejecutar `USP_ActualizarCita` y `USP_CancelarCita` de la sección 11 del script (son `CREATE OR ALTER`).

---

## Pendientes

### Citas
- [x] Registrar, reprogramar, cancelar y filtrar contra la BD.
- [x] Validar cruces de horario del odontólogo (y del paciente).
- [ ] Probar la pantalla dentro de la app.
- [ ] Avisar al equipo que ejecuten la parte "Citas" de la sección 11 del script en su base.
- [ ] Campo de pieza dental en el formulario (hoy se conserva la que tenía; en una cita nueva queda vacía).
- [ ] Citas de un odontólogo o tratamiento desactivado: el combo queda vacío al editarlas.
- [ ] Guardar `IdUsuarioRegistro` cuando el login valide contra `dbo.Usuario`.

### Pacientes
- [x] Capas completas de Paciente (registrar, actualizar, baja lógica) y anamnesis.
- [x] Búsqueda real por DNI, nombre o N.° de historia.
- [x] Validar DNI de 8 dígitos al guardar; leer el N.° de historia que genera la BD.
- [x] Historia clínica (Evolución) y plan de tratamiento desde la BD.
- [ ] Probar la pantalla dentro de la app.
- [ ] Avisar al equipo que ejecuten la parte "Pacientes" de la sección 11 del script en su base.
- [ ] Abonar desde el plan: abrir Pagos con el paciente y la fila ya elegidos.
- [ ] Al dar de baja, avisar si el paciente tiene citas futuras.
- [ ] RENIEC sigue simulado (no guarda `FechaVerificacionReniec`).
- [ ] Guardar en la BD el odontograma, el consentimiento y las imágenes (fuera del alcance pedido).
- [ ] Guardar el odontólogo de la anamnesis cuando el login sepa quién es el usuario.

### Atenciones
- [x] Procedimiento que registre la atención y marque la cita como Atendida en una sola transacción.
- [x] Usar el odontólogo real, no "Dr. M. Quispe" fijo.
- [ ] Probar la pestaña Evolución dentro de la app.
- [ ] Avisar al equipo que ejecuten la parte "Atenciones" de la sección 11 del script (SSMS, o `sqlcmd -I -f 65001`).
- [x] Conectar "Marcar atendida" del panel con `frmPacientes(idPaciente, idCita)`.
- [ ] Guardar `IdUsuarioRegistro` cuando el login valide contra `dbo.Usuario`.

### Panel principal
- [x] Indicadores desde la BD: citas de hoy, cobrado hoy y saldos (`USP_PanelIndicadores`, con `vw_Pagos` y `vw_SaldoPaciente`).
- [x] Citas del día y próximo paciente desde la BD; usar la fecha real.
- [x] "Reprogramar", "Abrir ficha" y el doble clic abren la cita o el paciente seleccionado.
- [x] Recordatorios de mañana desde la BD y `USP_MarcarRecordatorioEnviado` que guarda `FechaRecordatorio`.
- [x] Preguntar "¿Se envió el mensaje?" antes de marcar "Enviado"; avisar si el teléfono no es válido.
- [x] Quitar de `DatosDemo` todo lo de estos módulos.
- [ ] Probar el panel dentro de la app (con citas creadas para hoy y mañana).
- [ ] Avisar al equipo que ejecuten la parte "Panel principal" de la sección 11 del script (SSMS, o `sqlcmd -I -f 65001`).
- [ ] "Cobrar" debe abrir Pagos con el paciente elegido (requiere un constructor en `frmPagos`, que es de otro integrante).
- [ ] Borrar `DatosDemo.cs` cuando Login, Mantenimiento y Pagos lean de la BD.
- [ ] El texto fijo de `lblNotaWhatsApp` en el Designer todavía muestra el mensaje antiguo como ejemplo.
