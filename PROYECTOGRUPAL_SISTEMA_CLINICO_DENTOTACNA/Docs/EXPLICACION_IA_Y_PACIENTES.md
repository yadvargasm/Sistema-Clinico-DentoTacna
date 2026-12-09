# DentoTacna: cómo funcionan el Asistente IA y los módulos de Pacientes, Citas y Atenciones

**Responsable:** Gustavo
**Para qué sirve este documento:** explicar desde cero, en orden, cómo está hecho lo que implementamos,
para poder entenderlo y exponerlo. No es una bitácora: el registro día a día está en `ASISTENTE_IA.md`,
`PACIENTES_CITAS_ATENCIONES.md` y `BITACORA_GUSTAVO.md`.

**Contenido**

- **Parte 1: Asistente IA**
  1. La idea en una frase
  2. El recorrido de una pregunta
  3. Archivos y capas
  4. La base de datos del asistente: vistas y procedimientos `USP_IA_*`
  5. Cómo implementamos la API de Claude (y cómo cambiarla por otra IA, 5.12)
  6. El modo de respaldo por palabras clave
  7. El formulario `frmAsistente`
  8. Seguridad, privacidad y costo
- **Parte 2: Pacientes, Citas y Atenciones**
  9. Idea general y reglas de la base de datos
  10. Pacientes, con la API de RENIEC
  11. Citas, con la validación de cruces de horario
  12. Atenciones
  13. Panel principal
- **Anexo:** errores propios de la BD y resumen de procedimientos

---

# Parte 1 — Asistente IA

## 1. La idea en una frase

El asistente es un chat dentro del sistema (`frmAsistente`). El personal pregunta con sus palabras
("¿qué citas tengo mañana?", "¿cuánto debe María Castillo?") y recibe una respuesta con **datos reales de la base**.

Funciona en dos modos:

| Modo | Cuándo se usa | Cómo entiende la pregunta |
|---|---|---|
| **Claude Haiku 5.5** (principal) | La PC tiene la variable de entorno `ANTHROPIC_API_KEY` y hay internet | La IA de Anthropic entiende la pregunta y pide las consultas que necesita |
| **Palabras clave** (respaldo) | No hay API key, no hay internet o la IA falla | Busca palabras como "citas", "saldo", "cobrado" o "alergias" en la pregunta |

La regla más importante: **la IA nunca escribe SQL ni toca la base de datos**. Solo puede *pedir* una de
12 consultas de solo lectura que nosotros escribimos en C#. Nuestro código decide si la ejecuta, la ejecuta y le
devuelve el resultado. Esta técnica se llama **tool use** (uso de herramientas).

## 2. El recorrido de una pregunta

Ejemplo: el usuario escribe **"¿Cuánto debe María Castillo?"**

```
frmAsistente                    clsAsistente_N               ProveedorClaude              API de Anthropic
     │  mtdResponderAsync()           │                              │                            │
     │──────────────────────────────▶ │  ResponderAsync()            │                            │
     │                                │────────────────────────────▶ │  pregunta + instrucciones  │
     │                                │                              │  + 12 herramientas ──────▶ │
     │                                │                              │ ◀── "usa buscar_paciente   │
     │                                │                              │      con texto=María       │
     │                                │                              │      Castillo"             │
     │                                │  mtdBuscarPaciente()         │                            │
     │                                │ ◀─────────────────────────── │                            │
     │      clsAsistente_D → EXEC USP_IA_BuscarPaciente → SQL Server │                            │
     │                                │ ───── tabla ───────────────▶ │  resultado ──────────────▶ │
     │                                │                              │ ◀── "usa saldo_paciente    │
     │                                │                              │      con id_paciente=1"    │
     │      clsAsistente_D → EXEC USP_IA_SaldoPaciente → SQL Server  │  resultado ──────────────▶ │
     │                                │                              │ ◀── texto final + tabla    │
     │ ◀───────── clsRespuestaAsistente (texto + tabla) ──────────── │                            │
     │  dibuja la burbuja y la tabla                                 │                            │
```

Paso a paso:

1. `frmAsistente` llama a `clsAsistente_N.mtdResponderAsync(pregunta, idUsuario)`.
2. Si hay API key, `clsAsistente_N` le pasa la pregunta a `ProveedorClaude.ResponderAsync`.
3. `ProveedorClaude` envía a la API: la pregunta, las instrucciones del sistema (con la fecha de hoy) y la lista de herramientas.
4. Claude responde: "necesito `buscar_paciente` con `texto = "María Castillo"`".
5. Nuestro código ejecuta `USP_IA_BuscarPaciente` y le devuelve el resultado en texto.
6. Claude ve que es el paciente con `IdPaciente = 1` y pide `saldo_paciente` con `id_paciente = 1`.
7. Nuestro código ejecuta `USP_IA_SaldoPaciente` y le devuelve el resultado.
8. Con esos datos, Claude escribe la respuesta final: "María Elena Castillo Ugarte debe S/ 1 065.00…" y una tabla.
9. `ProveedorClaude` separa el texto de la tabla, `clsAsistente_N` guarda la pregunta en el historial
   (`USP_IA_RegistrarConsulta`) y el formulario lo muestra.

Si en el paso 2 no hay API key, o si la API falla, `clsAsistente_N` responde con **palabras clave** (sección 6).

## 3. Archivos y capas

El asistente respeta la arquitectura en capas del proyecto:

| Capa | Archivo | Qué hace |
|---|---|---|
| Entidad | `CapaEntidad/clsRespuestaAsistente.cs` | Lo que devuelve el asistente: `texto`, `tabla` (fila 0 = encabezados), `errorConexion`, `usoIA` y `avisoIA` |
| Datos | `CapaDatos/clsAsistente_D.cs` | Un método por procedimiento `USP_IA_*`. Solo arma el comando con parámetros tipados y devuelve un `DataTable` |
| Negocio | `CapaNegocio/clsAsistente_N.cs` | Decide si responde la IA o las palabras clave, valida rangos de fechas, busca pacientes y guarda el historial |
| Negocio | `CapaNegocio/IProveedorIA.cs` | Interfaz (contrato) de cualquier IA: `Nombre`, `ResponderAsync(pregunta)` y `Reiniciar()` |
| Negocio | `CapaNegocio/ProveedorClaude.cs` | La conexión con la API de Claude: herramientas, ciclo de *tool use* y conversión de la respuesta |
| Presentación | `frmAsistente.cs` | El chat: burbujas, tabla, "Escribiendo…", panel de estado |
| Base de datos | `BaseDatos/DentoTacnaDB.sql` (y `DentoTacnaDB_Azure.sql`) | Los 13 procedimientos `USP_IA_*` |

¿Por qué una interfaz `IProveedorIA`? Para que `clsAsistente_N` no dependa de Claude: si algún día se cambia
de proveedor de IA, se escribe otra clase con esos tres métodos y el resto del sistema no cambia.
Qué se toca exactamente y cómo se haría está en la sección 5.12.

## 4. La base de datos del asistente

### 4.1 Las vistas que usa

Los procedimientos del asistente no leen las tablas directamente (salvo `Paciente`), sino **vistas** que ya juntan
los datos. Así cada procedimiento es corto y el cálculo de saldos o alertas está en un solo lugar.

| Vista | Qué junta | Detalle importante |
|---|---|---|
| `vw_Citas` | `Cita` + `Paciente` + `Programa` + `Odontologo` + `Tratamiento` + `EstadoCita` | Arma el nombre completo, agrega "pieza 14" al tratamiento y calcula `Recordatorio`: *No aplica*, *Pendiente* o *Enviado* |
| `vw_PlanSaldo` | Cada fila del plan de tratamiento con lo pagado | `ACuenta` = suma de `PagoDetalle` de pagos **no anulados** (con `OUTER APPLY`); `Saldo = Precio − ACuenta`. Solo planes activos y sin filas canceladas (`IdEstadoPlan <> 4`) |
| `vw_SaldoPaciente` | Suma de `vw_PlanSaldo` por paciente | `HAVING SUM(Saldo) > 0`: solo los pacientes que deben |
| `vw_Pagos` | `Pago` + `Paciente` + `MetodoPago` | Separa fecha y hora, arma el concepto con `FOR XML PATH` y excluye los pagos anulados |
| `vw_Atenciones` | `Atencion` + `Paciente` + `Odontologo` | Historia clínica legible |
| `vw_AlertasPaciente` | Respuestas "SÍ" de la anamnesis | Une los `TextoAlerta` con " · " y el detalle entre paréntesis: *"hipertensión arterial · alergia a medicamento (Penicilina)"* |

### 4.2 Los procedimientos `USP_IA_*`, uno por uno

Son 13: **12 de solo lectura** (cada uno es una herramienta de la IA) y **1 que escribe**, solo para guardar el historial
del chat. Todos usan `CREATE OR ALTER` (se pueden volver a ejecutar sin borrar nada) y `SET NOCOUNT ON`
(no devuelven el mensaje "N filas afectadas", que no sirve a la app).

#### `USP_IA_CitasPorFecha (@Fecha, @IdEstadoCita = NULL)`
- **Qué devuelve:** las citas de un día: hora, paciente (con `IdPaciente` y N.° de historia), teléfono, tratamiento,
  odontólogo, estado y recordatorio.
- **Cómo:** `SELECT` sobre `vw_Citas` con `WHERE Fecha = @Fecha`. El filtro de estado es opcional con el patrón
  `(@IdEstadoCita IS NULL OR IdEstadoCita = @IdEstadoCita)`: si llega `NULL`, no filtra.
- **Herramienta:** `citas_del_dia`. Es la única que trae teléfono y recordatorio, por eso se usa para confirmar citas.

#### `USP_IA_BuscarPaciente (@Texto)`
- **Qué devuelve:** hasta 10 pacientes activos con `IdPaciente`, N.° de historia y nombre.
- **Cómo:** busca el texto dentro de "Nombres + Apellidos" con `LIKE '%texto%'`, o exacto en `NumeroHistoria`
  o `NumeroDocumento`.
- **Detalle:** compara con `COLLATE Latin1_General_CI_AI` (*Case Insensitive, Accent Insensitive*), así "maria"
  encuentra a "María". La intercalación normal de la base sí distingue tildes.
- **Herramienta:** `buscar_paciente`. La IA siempre la usa primero, porque las demás piden el `id_paciente`.

#### `USP_IA_SaldoPaciente (@IdPaciente)`
- **Qué devuelve:** las filas del plan de un paciente que tienen saldo: tratamiento, pieza, fecha, total, a cuenta y saldo.
- **Cómo:** `vw_PlanSaldo` con `Saldo > 0`. Las filas sin fecha van al final (`ORDER BY CASE WHEN Fecha IS NULL THEN 1 ELSE 0 END`).
- **Herramienta:** `saldo_paciente`.

#### `USP_IA_PacientesConSaldo`
- **Qué devuelve:** todos los pacientes que deben, del que más debe al que menos.
- **Cómo:** `vw_SaldoPaciente ORDER BY Saldo DESC`. Sin parámetros.
- **Herramienta:** `pacientes_con_saldo`.

#### `USP_IA_Cobrado (@Fecha)`
- **Qué devuelve:** lo cobrado en un día, agrupado por método de pago (número de pagos e importe).
- **Cómo:** `vw_Pagos` con `GROUP BY Metodo`, `COUNT(*)` y `SUM(Importe)`. Los anulados ya están excluidos en la vista.
- **Herramienta:** `cobrado_del_dia`.

#### `USP_IA_AlertasPaciente (@IdPaciente)`
- **Qué devuelve:** el texto de alertas médicas de la anamnesis. Sin filas = no tiene alertas.
- **Cómo:** lee `vw_AlertasPaciente`.
- **Herramienta:** `alertas_paciente`. Es lo único de la anamnesis que se envía a la IA, y solo cuando se pregunta por ello.

#### `USP_IA_UltimaVisita (@IdPaciente)`
- **Qué devuelve:** la última atención: fecha, odontólogo, pieza, motivo, diagnóstico y procedimiento.
- **Cómo:** `SELECT TOP (1)` de `vw_Atenciones` ordenado por fecha descendente (y por `IdAtencion` si hay dos el mismo día).
- **Herramienta:** `ultima_visita`.

#### `USP_IA_CitasPorRango (@Desde, @Hasta, @Odontologo = NULL)`
- **Qué devuelve:** las citas entre dos fechas: fecha, hora, paciente, tratamiento, odontólogo y estado.
- **Cómo:** `Fecha BETWEEN @Desde AND @Hasta`. Si llega `@Odontologo`, filtra por nombre con `LIKE` y sin distinguir tildes
  (sirve escribir solo "quispe").
- **Límite:** 31 días por consulta. No lo controla el SQL sino `clsAsistente_N.ValidarRango` (sección 5.7).
- **Herramienta:** `citas_rango` ("¿cómo está la semana?", "¿qué tiene el Dr. Quispe mañana?").

#### `USP_IA_CobradoPorRango (@Desde, @Hasta)`
- **Qué devuelve:** lo mismo que `USP_IA_Cobrado`, pero para un período.
- **Límite:** 366 días.
- **Herramienta:** `cobrado_rango` ("¿cuánto se cobró este mes?").

#### `USP_IA_HistorialAtenciones (@IdPaciente)`
- **Qué devuelve:** las últimas 10 atenciones del paciente, de la más reciente a la más antigua.
- **Cómo:** `SELECT TOP (10)` de `vw_Atenciones`.
- **Herramienta:** `historial_atenciones`.

#### `USP_IA_PlanPaciente (@IdPaciente)`
- **Qué devuelve:** el plan completo: tratamiento, pieza, odontólogo, fecha, estado, total, a cuenta, saldo y si firmó.
- **Diferencia con `USP_IA_SaldoPaciente`:** incluye también las filas ya pagadas (saldo 0).
- **Cómo:** `vw_PlanSaldo`; convierte `FirmaPaciente` (bit) en "Sí" / "No" con un `CASE`.
- **Herramienta:** `plan_tratamiento`.

#### `USP_IA_Estadisticas (@Desde, @Hasta)`
- **Qué devuelve:** un resumen del período en **una sola tabla** `Indicador | Detalle | Cantidad | Importe`.
- **Cómo:** une cinco consultas con `UNION ALL`, cada una con un número de orden:
  1. citas por estado;
  2. citas por odontólogo (sin canceladas);
  3. tratamientos agendados (sin canceladas);
  4. cobrado por método (con importe);
  5. pacientes nuevos registrados en el período.

  Al final ordena por ese número, luego por cantidad.
- **¿Por qué una sola tabla?** Porque a la IA se le devuelve un solo texto por herramienta, y así puede responder
  "¿qué tratamiento se agendó más?" o "¿cuántos pacientes nuevos hubo?" con una sola llamada.
- **Límite:** 366 días.
- **Herramienta:** `estadisticas`.

#### `USP_IA_RegistrarConsulta (@IdUsuario, @Pregunta, @Respuesta)`
- **Qué hace:** inserta la pregunta y la respuesta en la tabla `ConsultaAsistente` (con la fecha y hora de Perú por defecto).
- **Es la única escritura del asistente** y **no es una herramienta**: la IA no puede llamarla. La llama
  `clsAsistente_N` después de responder, con el usuario que inició sesión (`SesionUsuario.Actual`).

### 4.3 Resumen: herramienta → método → procedimiento

| Herramienta (lo que ve la IA) | Parámetros | Método de `clsAsistente_N` | Procedimiento |
|---|---|---|---|
| `citas_del_dia` | `fecha` | `mtdCitasPorFecha` | `USP_IA_CitasPorFecha` |
| `buscar_paciente` | `texto` | `mtdBuscarPaciente` | `USP_IA_BuscarPaciente` |
| `saldo_paciente` | `id_paciente` | `mtdSaldoPaciente` | `USP_IA_SaldoPaciente` |
| `pacientes_con_saldo` | — | `mtdPacientesConSaldo` | `USP_IA_PacientesConSaldo` |
| `cobrado_del_dia` | `fecha` | `mtdCobrado` | `USP_IA_Cobrado` |
| `alertas_paciente` | `id_paciente` | `mtdAlertasPaciente` | `USP_IA_AlertasPaciente` |
| `ultima_visita` | `id_paciente` | `mtdUltimaVisita` | `USP_IA_UltimaVisita` |
| `citas_rango` | `desde`, `hasta`, `odontologo` (opcional) | `mtdCitasPorRango` | `USP_IA_CitasPorRango` |
| `cobrado_rango` | `desde`, `hasta` | `mtdCobradoPorRango` | `USP_IA_CobradoPorRango` |
| `historial_atenciones` | `id_paciente` | `mtdHistorialAtenciones` | `USP_IA_HistorialAtenciones` |
| `plan_tratamiento` | `id_paciente` | `mtdPlanPaciente` | `USP_IA_PlanPaciente` |
| `estadisticas` | `desde`, `hasta` | `mtdEstadisticas` | `USP_IA_Estadisticas` |

## 5. Cómo implementamos la API de Claude

### 5.1 Qué se usó

| Pieza | Valor | Por qué |
|---|---|---|
| Proveedor | Anthropic (API de Claude) | Funciona en cualquier PC con internet; no hay que instalar un modelo en cada PC (se descartó Ollama) |
| Modelo | `claude-haiku-5-5` (Claude Haiku 5.5) | El más barato: US$ 0.10 por millón de tokens de entrada y US$ 0.50 de salida |
| SDK | Paquete NuGet oficial `Anthropic` (13.14.0) en `CapaNegocio` | Compatible con .NET Standard 2.0, sirve en .NET Framework 4.7.2 |
| API key | Variable de entorno de Windows `ANTHROPIC_API_KEY` | Nunca va en el código, en `App.config` ni en GitHub |
| Técnica | *Tool use* con 12 herramientas de solo lectura | La IA no ve la base ni escribe SQL |

Ajustes que pidió el SDK:
- `CapaNegocio.csproj` pasó a `<LangVersion>latest</LangVersion>`, porque el SDK usa propiedades `required` (C# 11).
- El proyecto principal tiene referencias directas a `System.Diagnostics.DiagnosticSource` y
  `System.Net.ServerSentEvents`: sin ellas MSBuild no copiaba esas DLL al `bin` y la app se caía al crear el cliente.

### 5.2 Activación: la API key

1. Se crea una key en console.anthropic.com (opción "En otro lugar", clave de API) con crédito cargado.
2. Se guarda una vez por PC: `setx ANTHROPIC_API_KEY "sk-ant-..."`.
3. Se reinicia Visual Studio para que la vea.

En el código, `ProveedorClaude.HayApiKey` solo revisa si la variable existe. La primera vez que se usa el asistente,
`clsAsistente_N` (propiedad `ProveedorIA`) hace esto:

```csharp
if (ProveedorClaude.HayApiKey) proveedorIA = new ProveedorClaude(this);
```

Si no hay key, `proveedorIA` queda en `null` y todo se responde con palabras clave. La guía para el equipo está en `ASISTENTE_IA_ACCESO.md`.

### 5.3 El cliente

En el constructor de `ProveedorClaude`:
- Se activa **TLS 1.2** si Windows no lo tiene por defecto (la API de Anthropic lo exige).
- Se crea `new AnthropicClient()`. El SDK lee solo la variable `ANTHROPIC_API_KEY`; por eso la key no aparece en ninguna línea de nuestro código.
- Recibe el `clsAsistente_N`, que es quien sabe ejecutar las consultas.

### 5.4 La petición a la API

Cada llamada (`cliente.Messages.Create`) envía:

| Campo | Valor | Para qué |
|---|---|---|
| `Model` | `claude-haiku-5-5` | El modelo |
| `MaxTokens` | 4096 | Largo máximo de la respuesta |
| `System` | `InstruccionesDelSistema()` | Las reglas del asistente (sección 5.5) |
| `Tools` | La lista `Herramientas` | Las 12 consultas que puede pedir |
| `Messages` | La conversación completa | La pregunta actual más las anteriores (para el seguimiento) |
| `OutputConfig.Effort` | `Low` | Le pide pensar poco: respuestas más rápidas y baratas, suficiente para consultas |

### 5.5 Las instrucciones del sistema

Es el texto que le dice a Claude quién es y qué reglas sigue. Se arma en cada pregunta porque lleva **la fecha de hoy**
(así entiende "mañana", "el viernes" o "este mes"). Las reglas son:

- Obtener los datos **siempre** con las herramientas; nunca inventar pacientes, horarios, montos ni diagnósticos.
- Solo consultar: si piden crear, cambiar o cancelar algo, explicar en qué módulo se hace.
- Para un paciente, usar primero `buscar_paciente`; si hay varios, preguntar cuál y mostrar el N.° de historia.
- Para períodos, usar las herramientas de rango. "Esta semana" = lunes a domingo; "este mes" = del 1 al último día.
- Formato: montos `S/ 1 065.00`, fechas `dd/mm/aaaa`, horas `hh:mm`.
- Responder en español, breve, sin negritas ni títulos, y con una sola tabla Markdown cuando haya varias filas.
- Si la pregunta no tiene que ver con la clínica, explicar qué puede consultar.

### 5.6 Cómo se define una herramienta

Para la API, una herramienta es un **nombre**, una **descripción** (que la IA lee para decidir cuándo usarla)
y un **esquema JSON** de sus parámetros. El método auxiliar `Herramienta(...)` lo arma:

```csharp
Herramienta("saldo_paciente",
    "Filas del plan de tratamiento de un paciente que tienen saldo pendiente: ...",
    IdPaciente());   // ("id_paciente", "integer", "IdPaciente devuelto por buscar_paciente.", true)
```

Cada parámetro es una tupla `(nombre, tipo, descripción, ¿obligatorio?)`. El método crea el objeto `Tool` con
`InputSchema.Properties` (los parámetros) e `InputSchema.Required` (solo los obligatorios). Así `odontologo`
en `citas_rango` es opcional y `desde` / `hasta` son obligatorios.

Los parámetros que se repiten (`Fecha()`, `Desde()`, `Hasta()`, `IdPaciente()`) están en métodos para no escribirlos 12 veces.

### 5.7 El ciclo de *tool use* (`ResponderAsync`)

Es el corazón de la implementación. Una pregunta puede necesitar varias consultas, así que se repite un ciclo
de **máximo 8 vueltas** (`MaxPasos`):

1. **Enviar** la conversación a la API.
2. **Revisar** cada bloque de la respuesta:
   - `TextBlock`: texto para el usuario. Se va juntando.
   - `ThinkingBlock` / `RedactedThinkingBlock`: el razonamiento interno de Claude. No se muestra, pero se
     **reenvía tal cual** (con su firma) en la siguiente vuelta, porque la API lo exige.
   - `ToolUseBlock`: Claude pide una herramienta. Se ejecuta en ese momento con `EjecutarHerramienta`.
3. Se agrega a la conversación lo que dijo Claude (`AssistantMessageParam`).
4. **¿Pidió herramientas?**
   - **Sí:** se le devuelven **todos los resultados en un solo mensaje** (`UserMessageParam` con varios
     `ToolResultBlockParam`, cada uno con el `ToolUseID` de su pedido) y se vuelve al paso 1.
   - **No:** ese texto es la respuesta final. Se guarda la conversación y se convierte para el chat.
5. Casos especiales:
   - `StopReason == "refusal"`: Claude se negó → "No puedo responder esa consulta."
   - Más de 8 vueltas → "La consulta necesitó demasiados pasos. Prueba con una pregunta más concreta."

### 5.8 Ejecutar la herramienta que pidió Claude

`EjecutarHerramienta` → `Ejecutar(nombre, parámetros)`:

1. Un `switch` según el nombre llama al método de `clsAsistente_N` que corresponde.
2. Los parámetros llegan en JSON y se leen con métodos que **validan**:
   - `LeerFecha`: exige el formato `AAAA-MM-DD` (`ParseExact`).
   - `LeerId`: acepta número o texto ("4").
   - `LeerTexto`: no puede venir vacío y se corta a 60 caracteres.
   - `LeerOpcional`: si no viene o viene vacío, devuelve `null`.
3. Los rangos de fechas se validan en `clsAsistente_N.ValidarRango`: la fecha final no puede ser anterior a la inicial;
   citas hasta 31 días (`MaxDiasCitas`) y reportes hasta 366 (`MaxDiasReportes`).
4. El `DataTable` se convierte en texto con `ComoTexto`: una línea de encabezados y una línea por fila, separadas por `|`.
   - Fechas en `dd/MM/yyyy`, horas en `hh:mm`, montos con 2 decimales y `—` para los nulos.
   - Se quitan las columnas internas `IdCita` e `IdEstadoCita`, que la IA no necesita.
   - Si no hay filas, se devuelve una frase ("No hay citas ese día.") para que la IA no invente nada.
5. **Si algo falla, no se cae el ciclo.** El error vuelve a Claude como resultado con `IsError = true` y Claude lo explica:

| Excepción | Lo que recibe Claude | Además |
|---|---|---|
| `SqlException`, `InvalidOperationException` | "No se pudo consultar la base de datos: …" | Marca `errorConexion` para que el formulario muestre "Sin conexión" |
| `ArgumentException`, `FormatException`, `KeyNotFoundException` | "Parámetros no válidos: …" (ej. "El rango no puede pasar de 31 días.") | Claude puede corregir y volver a pedir |

### 5.9 La memoria de la conversación

`ProveedorClaude` guarda la lista `historial` con todos los mensajes (preguntas, respuestas, pedidos y resultados de herramientas).
En cada pregunta nueva se envía completa, por eso entiende seguimientos como "¿y sus alergias?" sin repetir el nombre.

- El botón "Borrar conversación" llama a `Reiniciar()`, que la vacía.
- Si pasa de 40 mensajes (`MaxMensajes`), empieza de nuevo sola para no enviar cada vez más tokens.
- Solo se guarda cuando la pregunta terminó bien; si falló a la mitad, la conversación queda como estaba.

### 5.10 Convertir la respuesta para el chat (`ConvertirRespuesta`)

Claude responde en Markdown, pero el chat dibuja las tablas con su propio control. Por eso:
1. Las líneas que empiezan con `|` se toman como filas de la tabla; la fila separadora `|---|---|` se salta.
2. Lo demás queda como texto, sin `#` de títulos.
3. Se quitan `**`, `__` y comillas invertidas.
4. Si el texto quedó vacío pero hay tabla, se pone "Esto es lo que encontré:".

El resultado es un `clsRespuestaAsistente` con `texto`, `tabla` y `usoIA = true`.

### 5.11 Qué pasa si la API falla

`clsAsistente_N.mtdResponderAsync` envuelve la llamada a la IA en un `try/catch`. Cada error del SDK se convierte
en un aviso entendible y la pregunta se responde con palabras clave:

| Error | Aviso que ve el usuario |
|---|---|
| `AnthropicUnauthorizedException` | La API key de Anthropic no es válida. |
| `AnthropicRateLimitException` | Se alcanzó el límite de uso de la IA. Espera un momento. |
| `AnthropicIOException` / `HttpRequestException` | No hay conexión a internet. |
| `TaskCanceledException` | La IA tardó demasiado en responder. |
| Otra `AnthropicException` | La IA no está disponible (detalle). |

El formulario muestra la respuesta seguida de "(Respondí con palabras clave: *aviso*)". **El asistente nunca se queda sin responder.**

### 5.12 Cómo cambiar Claude por otra IA

Si algún día hay que dejar de usar Claude (por ejemplo, por costo, porque la clínica prefiere otro proveedor
o porque se quiere un modelo local), el cambio queda **encerrado en la Capa de Negocio**. Esta es la idea:

```
frmAsistente  ──▶  clsAsistente_N  ──▶  IProveedorIA  ◀── ProveedorClaude   (hoy)
                         │                            ◀── ProveedorOtraIA   (mañana)
                         ▼
                  clsAsistente_D ──▶ USP_IA_* (no cambian)
```

`clsAsistente_N` guarda la IA en una variable de tipo **`IProveedorIA`**, no de tipo `ProveedorClaude`.
Por eso, al responder, solo llama a `ProveedorIA.ResponderAsync(pregunta)`, `ProveedorIA.Nombre` y
`ProveedorIA.Reiniciar()`, sin saber qué IA hay detrás.

#### Qué NO cambia

| Parte | Por qué no cambia |
|---|---|
| `frmAsistente` (Presentación) | Solo habla con `clsAsistente_N` y recibe un `clsRespuestaAsistente`. Muestra el nombre que dé `mtdModo()` |
| `clsAsistente_D` (Datos) y los 13 `USP_IA_*` | Las consultas son las mismas; la nueva IA usará las mismas 12 herramientas |
| `clsRespuestaAsistente` (Entidad) | La nueva IA devuelve el mismo objeto: `texto`, `tabla`, `usoIA`, `errorConexion` |
| Modo de palabras clave | No usa IA; sigue siendo el respaldo |
| Los métodos de consulta de `clsAsistente_N` (`mtdCitasPorFecha`, `mtdSaldoPaciente`…) y `ValidarRango` | Son las herramientas; cualquier IA las llama igual |

#### Qué SÍ cambia (paso a paso)

**Paso 1. Crear la clase nueva en `CapaNegocio`**, por ejemplo `ProveedorOtraIA.cs`, que implemente la interfaz:

```csharp
public class ProveedorOtraIA : IProveedorIA
{
    private readonly clsAsistente_N consultas;          // para ejecutar las herramientas
    public ProveedorOtraIA(clsAsistente_N consultas) { this.consultas = consultas; }

    public static bool HayApiKey
    {
        get { return !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTRAIA_API_KEY")); }
    }

    public string Nombre { get { return "Otra IA"; } }   // se ve en el formulario

    public void Reiniciar() { /* vaciar su historial */ }

    public async Task<clsRespuestaAsistente> ResponderAsync(string pregunta)
    {
        // 1. enviar pregunta + instrucciones + herramientas con el SDK o HTTP del nuevo proveedor
        // 2. si pide una herramienta: ejecutarla con "consultas" y devolverle el resultado
        // 3. repetir hasta que responda texto; devolver un clsRespuestaAsistente
    }
}
```

Lo que hay que reescribir dentro de esa clase es lo que es **propio de cada proveedor**:

| En `ProveedorClaude` hoy | En la clase nueva |
|---|---|
| `new AnthropicClient()` y `cliente.Messages.Create(...)` | El cliente del nuevo proveedor (su NuGet o un `HttpClient` con su URL) |
| Modelo `claude-haiku-5-5`, `Effort.Low` | El nombre de modelo y opciones del nuevo proveedor |
| La lista `Herramientas` con objetos `Tool` / `InputSchema` | Las mismas 12 herramientas, pero en el formato que pida el nuevo proveedor. Casi todos usan nombre + descripción + esquema JSON, así que los textos se copian |
| Leer `ToolUseBlock`, `ThinkingBlock`, `TextBlock` y responder con `ToolResultBlockParam` | Leer y responder con los tipos de mensaje del nuevo proveedor |

Y lo que se puede **copiar tal cual** de `ProveedorClaude`, porque no depende de Claude:
- `InstruccionesDelSistema()` (las reglas del asistente);
- `Ejecutar(nombre, parámetros)`: el `switch` que llama a `consultas.mtdXxx` (solo cambia cómo llegan los parámetros);
- `ComoTexto` y `Valor` (convertir el `DataTable` en texto);
- `ConvertirRespuesta` y `Limpiar` (separar la tabla Markdown del texto).

  Si se quiere evitar copiarlos, se pueden mover a una clase común (por ejemplo `HerramientasAsistente`) que usen las dos.

**Paso 2. Cambiar una línea en `clsAsistente_N`** (propiedad `ProveedorIA`), que es el único lugar donde se elige la IA:

```csharp
// hoy
if (ProveedorClaude.HayApiKey) proveedorIA = new ProveedorClaude(this);

// con otra IA
if (ProveedorOtraIA.HayApiKey) proveedorIA = new ProveedorOtraIA(this);
```

También se podrían dejar las dos, por orden de preferencia:

```csharp
if (ProveedorClaude.HayApiKey)      proveedorIA = new ProveedorClaude(this);
else if (ProveedorOtraIA.HayApiKey) proveedorIA = new ProveedorOtraIA(this);
```

**Paso 3. Cambiar los `catch` de `mtdResponderAsync`.** Es la única parte de `clsAsistente_N` que todavía conoce a
Anthropic: atrapa `AnthropicUnauthorizedException`, `AnthropicRateLimitException`, etc. (y por eso tiene
`using Anthropic.Exceptions;`). Hay que reemplazarlos por las excepciones del nuevo SDK, o mejor, hacer que la clase nueva
atrape sus propios errores y lance uno común con el aviso ya escrito. Los `catch` de `HttpRequestException` y
`TaskCanceledException` sirven para cualquier proveedor.

**Paso 4. Proyectos y configuración.**
- Agregar el paquete NuGet del nuevo proveedor en `CapaNegocio.csproj` (si tiene SDK) y la clase nueva a `<Compile Include>`.
- Guardar su key en otra variable de entorno con `setx` (nunca en el código).
- Si ya no se usa Claude: quitar el paquete `Anthropic`, `ProveedorClaude.cs`, los `catch` de Anthropic y, en
  `PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA.csproj`, las referencias a `System.Diagnostics.DiagnosticSource` y
  `System.Net.ServerSentEvents`, que se agregaron solo por ese SDK.

#### Requisito del nuevo proveedor

La IA nueva tiene que soportar **llamada a herramientas** (*tool use* / *function calling*). Si no lo soporta, no puede pedir
las consultas y solo inventaría datos; en ese caso es mejor quedarse con el modo de palabras clave.

#### Resumen

| Archivo | ¿Cambia? |
|---|---|
| `frmAsistente.cs` | No |
| `clsRespuestaAsistente.cs` | No |
| `clsAsistente_D.cs` y `USP_IA_*` | No |
| `IProveedorIA.cs` | No |
| `ProveedorOtraIA.cs` | **Nuevo** |
| `clsAsistente_N.cs` | **Sí, poco:** la línea que crea el proveedor y los `catch` de Anthropic |
| `CapaNegocio.csproj` | **Sí:** paquete y clase nueva |
| `ProveedorClaude.cs` | Se deja como alternativa o se borra |

## 6. El modo de respaldo por palabras clave

Está en `clsAsistente_N.ResponderPalabrasClave` y usa los mismos métodos de consulta que la IA.

1. **Normaliza** la pregunta: minúsculas, sin tildes ni signos (`¿Cuánto se cobró?` → `cuanto se cobro`).
2. **Detecta la fecha:** `hoy`, `mañana`, `ayer`, `dd/mm` o `dd/mm/aaaa`.
3. **Elige la consulta** por la primera palabra clave que encuentre:

| Si la pregunta contiene | Consulta | Fecha por defecto |
|---|---|---|
| `confirm` | Citas "Sin confirmar" | hoy |
| `recordatorio` | Citas con recordatorio pendiente (sin canceladas) | mañana |
| `cobr`, `recaud` | Cobrado por método de pago | hoy |
| `alergi`, `alerta` | Alertas de la anamnesis | — |
| `visita`, `vino` | Última atención | — |
| `saldo`, `debe`, `deuda` | Con nombre: saldo del paciente. Sin nombre: lista de quienes deben | — |
| `cita` o una fecha | Citas del día con conteo por estado | hoy |
| nada de lo anterior | Mensaje de ayuda con las palabras que entiende | — |

4. **Busca al paciente:** quita palabras de relleno ("saldo", "de", "la", "paciente"…), busca por la palabra más larga
   y se queda con quien tenga **todas** las palabras (`saldo maria castillo` → María Elena Castillo). Si hay varios,
   muestra la lista con su N.° de historia.
5. Si la base no responde, devuelve el motivo con `errorConexion = true` en vez de caerse.

El texto del usuario **nunca se ejecuta como SQL**: siempre va como parámetro (`@Texto`). Escribir
`1=1; DROP TABLE Paciente --` solo devuelve el mensaje de ayuda.

## 7. El formulario `frmAsistente`

- La respuesta es **asíncrona** (`async/await`): la ventana no se congela mientras la IA piensa. Aparece la burbuja
  "Escribiendo…" y se desactiva "Enviar".
- Llama a `mtdResponderAsync(pregunta, idUsuario)`, con el `IdUsuario` de la sesión (`SesionUsuario.Actual`),
  así el historial queda guardado por usuario en `ConsultaAsistente`.
- Dibuja el texto en una burbuja y, si hay `tabla`, la tabla debajo.
- El subtítulo y el panel *Estado* dicen "Conectado · Claude Haiku 5.5" o "Conectado · Palabras clave" (`mtdModo()`),
  o "Sin conexión a la BD" en rojo si falló la base.
- El diseño (`.Designer.cs`) original se mantuvo.

## 8. Seguridad, privacidad y costo

- **Solo lectura:** la IA no tiene ninguna herramienta que escriba. No puede crear, mover, confirmar ni cancelar citas,
  registrar pagos ni cambiar fichas. La única escritura (el historial) la hace nuestro código, no la IA.
- **Sin SQL de la IA:** la IA elige una herramienta y manda parámetros; los parámetros se validan en C# y van tipados a procedimientos.
- **Mínimo de datos:** a Anthropic solo llegan las columnas de los `USP_IA_*`. **No** se envían DNI, dirección,
  responsable, imágenes ni la anamnesis completa (solo el texto de alertas cuando se pregunta).
- **API key:** solo en la variable de entorno; una key por persona, compartida por privado y revocable.
- **Costo:** con Haiku 5.5 una pregunta cuesta fracciones de centavo; todo el curso cuesta menos de US$ 1.

---

# Parte 2 — Pacientes, Citas y Atenciones

## 9. Idea general y reglas de la base de datos

Antes, los formularios de Pacientes, Citas y el Panel tenían la interfaz completa pero **no guardaban nada**: todo salía
de `DatosDemo.cs`. Los conectamos a la base siguiendo el mismo patrón en cada módulo:

```
Formulario (frmX)  →  Capa de Negocio (clsX_N)  →  Capa de Datos (clsX_D)  →  Procedimiento (USP_*)
   muestra y pide       valida y arma mensajes        solo ejecuta el SP         guarda / consulta
```

Reglas que se repiten en los procedimientos y conviene entender una vez:

| Técnica | Dónde se usa | Para qué |
|---|---|---|
| `CREATE OR ALTER` | Todos | Se pueden volver a ejecutar sin borrar el objeto |
| Parámetro `= NULL` + `(@X IS NULL OR col = @X)` | Listados y búsquedas | Filtros opcionales: `NULL` = no filtrar |
| `OUTPUT` + `SCOPE_IDENTITY()` | Registrar cita, paciente, atención, fila del plan | Devolver a la app el Id recién creado |
| `SET XACT_ABORT ON` + `BEGIN/COMMIT TRANSACTION` | Citas, plan, atención | Si algo falla, se deshace todo: nunca queda nada a medias |
| `THROW 5000x, 'mensaje', 1` | Citas y atenciones | Error propio con un mensaje claro que Negocio muestra tal cual (ver anexo) |
| `sp_getapplock` | Registrar y actualizar cita | Candado para que dos recepcionistas no reserven el mismo horario a la vez |
| `WITH (UPDLOCK, HOLDLOCK)` | Plan y atención | Bloquea la fila leída hasta terminar la transacción |
| `SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'` | Fechas de modificación | Hora de Perú, aunque el servidor (Azure) esté en otra zona |

La validación se hace **dos veces**: en Negocio (mensaje amigable antes de ir a la base) y otra vez en la base al guardar
(la que manda de verdad si dos usuarios trabajan al mismo tiempo).

## 10. Pacientes

**Formulario:** `frmPacientes` · **Capas:** `clsPaciente`, `clsAnamnesis`, `clsPlanDetalle`, `clsAtencion` (Entidad),
`clsPaciente_D` (Datos), `clsPaciente_N` (Negocio).

### 10.1 Procedimientos

**Combos**
- `USP_ListarTiposDocumento`: tipos de documento activos (DNI, carnet, pasaporte…) con su `LongitudMax`.
- `USP_ListarProgramas`: programas activos (Ortodoncia, Implantes…).

**Ficha del paciente**
- `USP_BuscarPacientes (@Texto, @IdPrograma)`: busca pacientes **activos** por N.° de historia, documento o nombre.
  El nombre se compara en tres órdenes ("Nombres Apellidos", "Apellidos Nombres" y "Apellidos, Nombres"), así encuentra
  "castillo maria" y "maria castillo". Un texto vacío se convierte en `NULL` con `NULLIF(LTRIM(RTRIM(...)))` y trae a todos.
- `USP_ObtenerPaciente (@IdPaciente)`: la ficha completa, con el nombre del programa y del odontólogo que hizo la anamnesis
  (`LEFT JOIN`, porque puede no haber).
- `USP_BuscarDocumentoPaciente (@IdTipoDocumento, @NumeroDocumento, @IdPaciente)`: dice quién ya usa ese documento,
  excluyendo al paciente que se está editando. Cuenta **también a los dados de baja**, porque el índice único
  `UQ_Paciente_Documento` los incluye. Negocio arma el mensaje: *"Ese documento ya pertenece a María Elena Castillo Ugarte (HC-00001)."*
- `USP_RegistrarPaciente (...)`: inserta y devuelve dos `OUTPUT`: el `@IdPaciente` y el `@NumeroHistoria`.
  El N.° de historia no lo calcula la app: es una **columna calculada** de la tabla (`HC-00001`), y el procedimiento lo lee
  después del `INSERT`. También guarda `@FechaVerificacionReniec` (sección 10.3).
- `USP_ActualizarPaciente (...)`: actualiza todos los datos de la ficha.
- `USP_DesactivarPaciente (@IdPaciente)`: **baja lógica** (`Activo = 0`). No se borra porque el paciente tiene citas,
  atenciones y pagos que deben conservarse.

**Anamnesis (antecedentes médicos)**
- `USP_ListarPreguntasAnamnesis`: las 12 preguntas activas, en orden, con su `TextoAlerta` (lo que sale en rojo) y si requieren detalle.
- `USP_ListarAnamnesisPaciente (@IdPaciente)`: las respuestas del paciente.
- `USP_GuardarRespuestaAnamnesis (@IdPaciente, @IdPregunta, @Respuesta, @Detalle)`: "inserta o reemplaza".
  Primero intenta `UPDATE`; si `@@ROWCOUNT = 0` (no existía), hace `INSERT`.
- `USP_ActualizarAnamnesisPaciente (@IdPaciente, @Otros, @IdOdontologo)`: guarda el texto "Otros" y la fecha de la última actualización.

  Las 12 respuestas se guardan desde `clsPaciente_D` dentro de **una `SqlTransaction`**: si falla una, no queda la anamnesis a medias.

**Historia clínica y plan**
- `USP_ListarAtencionesPaciente (@IdPaciente)`: la pestaña Evolución, desde `vw_Atenciones`, de la más reciente a la más antigua.
- `USP_ObtenerPlanActivo (@IdPaciente)`: la cabecera del plan activo más reciente.
- `USP_ListarPlanPaciente (@IdPaciente)`: las filas del plan con "A cuenta" y "Saldo", desde `vw_PlanSaldo`.
- `USP_AgregarDetallePlan (...)`: en **una transacción**:
  1. busca el plan activo del paciente con `UPDLOCK, HOLDLOCK` (para que dos usuarios no creen dos planes a la vez);
  2. si no tiene, crea la cabecera (`PlanTratamiento`); si tiene, actualiza su descripción;
  3. agrega la fila (`PlanTratamientoDetalle`) y devuelve su Id.

### 10.2 Validaciones de la Capa de Negocio (`clsPaciente_N`)

- **Documento:** DNI de 8 dígitos; otros documentos con letras, números, `.` y `-`, máximo 12. No puede estar repetido.
- **Datos:** nombres y apellidos obligatorios (máx. 60); nacimiento no futuro (opcional); sexo, teléfono
  (al menos 6 dígitos) y programa obligatorios; correo con `@` y `.`.
- **Menores de 18 años:** responsable y su DNI obligatorios. En adultos no se guardan.
- **Anamnesis:** si responde SÍ a "¿Alergia…?" o "¿Toma medicamentos?" tiene que escribir cuál.
- **Plan:** tratamiento obligatorio, total mayor que cero y pieza válida en **numeración FDI**
  (11–18, 21–28, 31–38, 41–48 y temporales 51–55, 61–65, 71–75, 81–85).
- **Abonar:** no se registra en Pacientes sino en Pagos, porque un pago necesita método, N.° de operación y recibo.

### 10.3 La API de RENIEC

Sirve para completar automáticamente nombres y apellidos con el DNI, y dejar constancia de que se verificaron.

| Pieza | Valor |
|---|---|
| Servicio | `https://api.endpoint.pe/v1/dni/{dni}` (endpoint.pe) |
| Clase | `CapaNegocio/clsReniec_N.cs`, método `ConsultarDni(dni)` |
| Respuesta | `CapaEntidad/clsRespuestaReniec.cs` (`success`, `message`, `data` con `dni`, `nombres`, `apellido_paterno`, `apellido_materno`) |
| Token | Variable de entorno `RENIEC_API_TOKEN` (antes estaba escrito en el código; se movió el 07/12/2026) |

Cómo funciona `ConsultarDni`:
1. Valida que el DNI tenga 8 dígitos (`^[0-9]{8}$`); si no, `ArgumentException`.
2. Si falta la variable `RENIEC_API_TOKEN`, lanza `InvalidOperationException` con el nombre de la variable.
3. Hace un `GET` con `HttpClient` (un solo cliente estático, *timeout* de 15 s) y la cabecera `Authorization: Bearer <token>`.
4. Si responde **404**, devuelve "DNI no encontrado en RENIEC." Si responde otro error, lanza una excepción con el código.
5. Si responde bien, convierte el JSON con `System.Text.Json` en `clsRespuestaReniec`.

En `frmPacientes`, el botón **RENIEC** (`btnReniec_Click`, asíncrono):
1. Valida los 8 dígitos y desactiva el botón ("Consultando...").
2. Si la respuesta es correcta **y el DNI devuelto es el mismo que se pidió**, llena Nombres y "Apellido paterno + materno",
   muestra "Datos verificados con RENIEC hoy" y guarda `fechaVerificacionReniec`.
3. Esa fecha se envía a `USP_RegistrarPaciente` / `USP_ActualizarPaciente` en `@FechaVerificacionReniec`.
   Al abrir un paciente verificado se ve "Datos verificados con RENIEC el dd/mm/aaaa".
4. Cualquier error se muestra como aviso; el resto de la ficha sigue funcionando.

## 11. Citas

**Formulario:** `frmCitas` · **Capas:** `clsCita` / `clsEstadoCita` (Entidad), `clsCita_D` (Datos), `clsCita_N` (Negocio).

### 11.1 Qué es un "cruce" de horario

No basta con comparar la hora de inicio: una endodoncia de 90 minutos a las 09:00 ocupa al odontólogo hasta las 10:30.
Por eso se usa la **duración del tratamiento** (`Tratamiento.DuracionMin`).

Dos citas se cruzan si **se superponen** sus intervalos:

```
inicio_nueva < fin_existente   Y   inicio_existente < fin_nueva
```

Y se valida a **dos personas**: el odontólogo (no puede atender a dos a la vez) y el paciente (no puede estar en dos citas
con distintos doctores). Las citas canceladas no cuentan: el estado tiene la columna `OcupaHorario`, que vale 0 en "Cancelada".

### 11.2 `fn_CrucesCita`: la función que detecta cruces

Es una **función de tabla** (devuelve filas, se usa como una tabla en un `FROM`). Recibe la cita propuesta
(`@IdCita`, `@IdPaciente`, `@IdOdontologo`, `@IdTratamiento`, `@Fecha`, `@Hora`) y devuelve las citas que chocan con ella:

1. Toma las citas del mismo día cuyo estado `OcupaHorario = 1`.
2. Del mismo odontólogo **o** del mismo paciente.
3. Excluye la propia cita cuando se está editando (`c.IdCita <> @IdCita`), para que no choque consigo misma.
4. Convierte las horas en minutos desde las 00:00 (`DATEDIFF(MINUTE, '00:00', hora)`), calcula el fin de la propuesta
   sumando la duración de su tratamiento (con `CROSS APPLY`) y aplica la fórmula de superposición.
5. Devuelve de cada cruce: Id, hora de inicio y de fin, tipo (`'O'` = choca con el odontólogo, `'P'` = con el paciente),
   paciente y odontólogo.

Se escribió una sola vez y la usan tres procedimientos.

### 11.3 Procedimientos

- `USP_ListarCitas (@Fecha, @IdOdontologo, @IdEstadoCita)`: la grilla de Citas (y del panel). Los tres filtros son opcionales.
- `USP_ListarEstadosCita`: Programada, Sin confirmar, Confirmada, En consulta, Atendida y Cancelada, con `OcupaHorario`.
- `USP_ListarPacientesActivos`: el combo de pacientes.
- `USP_BuscarCruceCita (...)`: el **primer** cruce (prioriza el del odontólogo), para que Negocio arme el mensaje:
  *"Martín Quispe Rojas ya tiene una cita de 09:00 a 10:30 con María Elena Castillo Ugarte (cita N.° 10008). Elija otra hora u otro odontólogo."*
- `USP_RegistrarCita (...)`, con `@IdCita OUTPUT`:
  1. abre una transacción y toma el candado `sp_getapplock` sobre el recurso `'DentoTacna_Agenda'`: mientras una recepcionista
     guarda, la otra espera;
  2. **vuelve a revisar** el cruce con `fn_CrucesCita`; si hay, `THROW 50001`;
  3. inserta la cita y devuelve el Id.

  ¿Por qué revisar otra vez si Negocio ya revisó? Porque entre la revisión y el guardado otra persona pudo reservar ese horario.
  Con el candado, de dos reservas simultáneas solo una lo consigue.
- `USP_ActualizarCita (...)`: el mismo candado y, antes de actualizar, valida:
  - `50003` si la cita ya no existe;
  - `50002` si se intenta reprogramar una cita Atendida, o cambiarle estado, paciente, odontólogo o tratamiento;
  - `50002` si se intenta poner "Atendida" a mano (ese estado solo lo pone `USP_RegistrarAtencion`);
  - `50001` si hay cruce.

  Si cambia la fecha o la hora, borra `FechaRecordatorio` (el recordatorio vuelve a "Pendiente", porque el anterior tenía otra hora).
- `USP_CancelarCita (@IdCita)`: no borra, pasa a estado 6 (Cancelada). La condición va **dentro del mismo `UPDATE`**
  (`IdEstadoCita NOT IN (5, 6)`), así nadie puede registrar la atención entre la revisión y la cancelación. Si no se actualizó
  ninguna fila, dice por qué: no existe (50003), está atendida o ya estaba cancelada (50002).

### 11.4 Reglas de `clsCita_N.mtdGuardarCita`

- Paciente, odontólogo, tratamiento y estado obligatorios; observaciones ≤ 500.
- Una cita nueva no puede crearse como Atendida ni Cancelada.
- No se puede agendar ni reprogramar a una fecha u hora pasada.
- Una cita atendida no se reprograma ni cambia de estado, paciente, odontólogo o tratamiento.
- Si la base rechaza el guardado (errores 50000+), se muestra su mensaje.

En el formulario: "Eliminar" pasó a ser **"Cancelar cita"**, el filtro de fecha tiene casilla (sin marcar = todas las fechas)
y al cambiar la fecha u hora de una cita pregunta "¿Reprogramar la cita N.° … del … al …?".

## 12. Atenciones

Una atención es lo que el odontólogo registra en la historia clínica (motivo, diagnóstico, procedimiento) en la pestaña
**Evolución** de `frmPacientes`. **Capas:** `clsAtencion` (Entidad), `clsAtencion_D` (Datos), `clsAtencion_N` (Negocio).

### 12.1 La regla principal

**La atención y la cita se guardan juntas.** Al registrar la atención, la cita pasa a "Atendida" en la misma transacción.
Y "Atendida" **solo** se puede poner así (Citas lo rechaza). Resultado: nunca hay una cita atendida sin su atención en la
historia clínica, ni una atención que deje la cita en otro estado.

También se permite una atención **sin cita** (urgencias): se elige "Sin cita (atención directa)" y no cambia ninguna cita.

### 12.2 Procedimientos

- `USP_ListarCitasPorAtender (@IdPaciente, @Hasta)`: las citas del paciente que se pueden atender:
  no atendidas ni canceladas (`NOT IN (5, 6)`), de hoy o antes (`Fecha <= @Hasta`; una cita futura no se atiende)
  y sin atención registrada (`NOT EXISTS` en `Atencion`). La más reciente primero.
- `USP_RegistrarAtencion (...)`, con `@IdAtencion OUTPUT`, todo en una transacción con `XACT_ABORT`:
  1. Si viene `@IdCita`, lee la cita **bloqueándola** (`UPDLOCK, HOLDLOCK`) y valida:
     - `50003` la cita ya no existe;
     - `50002` es de otro paciente;
     - `50002` está cancelada;
     - `50002` ya tiene una atención;
     - `50002` la cita es de una fecha posterior a la atención.
  2. Inserta la atención en `dbo.Atencion`.
  3. Si hay cita, la pone en estado 5 (Atendida).

  Si falla cualquier paso (por ejemplo, un odontólogo que no existe), se deshace todo: la cita sigue como estaba y no queda atención.

### 12.3 Negocio y formulario

`clsAtencion_N.mtdRegistrarAtencion` valida: paciente, odontólogo, motivo y diagnóstico obligatorios; largos de 200, 300 y
1000 caracteres; pieza FDI y fecha no futura. La fecha de la atención es la de la cita (permite registrar después la de ayer)
o, sin cita, la de hoy.

En `frmPacientes`, al elegir la cita se proponen su odontólogo, su pieza y su tratamiento como motivo (se pueden corregir).
Al guardar recarga la evolución y avisa "Atención registrada y cita marcada como atendida".

## 13. Panel principal

`frmPrincipal` es la pantalla de inicio. **Capas:** `clsPanel` (Entidad), `clsPanel_D` (Datos), `clsPanel_N` (Negocio).
Usa la fecha real (`DateTime.Today`).

### 13.1 Procedimientos

- `USP_PanelIndicadores (@Hoy)`: **una sola fila** con todos los indicadores, calculados con subconsultas:
  - `CitasHoy` (sin canceladas), `Atendidas` y `SinConfirmar`;
  - `CitasManana` y `RecordatoriosPendientes` (con "recordar un día antes" y sin `FechaRecordatorio`);
  - `CobradoHoy` (suma de `vw_Pagos`) y `SaldosPendientes` (suma de `vw_SaldoPaciente`).
- `USP_ResumenPacientePanel (@IdPaciente)`: para el recuadro "Próximo paciente": sus alertas, su saldo (0 si no debe)
  y si firmó el último consentimiento (`NULL` si no tiene ninguno).
- `USP_MarcarRecordatorioEnviado (@IdCita)`: guarda la hora del recordatorio solo si estaba pendiente y la cita no está
  cancelada. Devuelve `Marcadas` (1 o 0) para saber si se guardó.

Las citas de hoy y los recordatorios de mañana reutilizan `USP_ListarCitas`.

### 13.2 Lógica en `clsPanel_N`

- **Próximo paciente (`mtdProximaCita`):** si hay una cita "En consulta", es esa. Si no, la primera de hoy que no esté atendida
  ni cancelada y que todavía no haya terminado (hora + duración). Si no queda nadie: "No hay más pacientes hoy".
- **Recordatorio por WhatsApp (botón "Avisar"):** no usa una API de pago; usa el enlace público `https://wa.me/<número>?text=<mensaje>`.
  - `mtdNumeroWhatsApp` deja solo los dígitos y agrega `51` (Perú) si no empieza con `+`; con menos de 9 dígitos es inválido.
  - `mtdMensajeRecordatorio` arma el texto con nombre, fecha, hora, tratamiento y odontólogo.
  - Se abre WhatsApp, se pregunta "¿Se envió el mensaje?" y **solo con un Sí** se llama a `USP_MarcarRecordatorioEnviado`.
- **Marcar atendida:** abre la ficha del paciente en Evolución con la cita elegida (`frmPacientes(idPaciente, idCita)`),
  porque la atención exige diagnóstico.
- **Reprogramar / doble clic:** abre Citas en esa fecha y con esa cita elegida (`frmCitas(fecha, idCita)`).

---

# Anexo

## A. Errores propios de la base de datos

| Código | Significado | Ejemplos de mensaje |
|---|---|---|
| `50001` | Cruce de horario | "El horario se cruza con otra cita del odontólogo o del paciente." |
| `50002` | La operación no se permite por el estado de la cita | "Una cita atendida no se puede reprogramar." · "La cita está cancelada; no se puede atender." · "Esa cita ya tiene una atención registrada." |
| `50003` | El registro ya no existe | "La cita ya no existe." |

La Capa de Negocio reconoce los errores `50000` o mayores y muestra el mensaje tal cual al usuario.

## B. Procedimientos por módulo

| Módulo | Procedimientos y funciones |
|---|---|
| Asistente IA (13) | `USP_IA_CitasPorFecha`, `USP_IA_BuscarPaciente`, `USP_IA_SaldoPaciente`, `USP_IA_PacientesConSaldo`, `USP_IA_Cobrado`, `USP_IA_AlertasPaciente`, `USP_IA_UltimaVisita`, `USP_IA_CitasPorRango`, `USP_IA_CobradoPorRango`, `USP_IA_HistorialAtenciones`, `USP_IA_PlanPaciente`, `USP_IA_Estadisticas`, `USP_IA_RegistrarConsulta` |
| Citas (7 + función) | `fn_CrucesCita`, `USP_ListarCitas`, `USP_ListarEstadosCita`, `USP_ListarPacientesActivos`, `USP_BuscarCruceCita`, `USP_RegistrarCita`, `USP_ActualizarCita`, `USP_CancelarCita` |
| Pacientes (16) | `USP_ListarTiposDocumento`, `USP_ListarProgramas`, `USP_BuscarPacientes`, `USP_ObtenerPaciente`, `USP_BuscarDocumentoPaciente`, `USP_RegistrarPaciente`, `USP_ActualizarPaciente`, `USP_DesactivarPaciente`, `USP_ListarPreguntasAnamnesis`, `USP_ListarAnamnesisPaciente`, `USP_GuardarRespuestaAnamnesis`, `USP_ActualizarAnamnesisPaciente`, `USP_ListarAtencionesPaciente`, `USP_ObtenerPlanActivo`, `USP_ListarPlanPaciente`, `USP_AgregarDetallePlan` |
| Atenciones (2) | `USP_ListarCitasPorAtender`, `USP_RegistrarAtencion` |
| Panel principal (3) | `USP_PanelIndicadores`, `USP_ResumenPacientePanel`, `USP_MarcarRecordatorioEnviado` |

Todos están en `BaseDatos/DentoTacnaDB.sql` (local) y `BaseDatos/DentoTacnaDB_Azure.sql` (Azure). Para crear la base local:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -b -i BaseDatos\DentoTacnaDB.sql
```

`-f 65001` lee el archivo como UTF-8 (sin eso, los mensajes salen con tildes rotas, "atenciÃ³n").

## C. Variables de entorno que usa esta parte

| Variable | Para qué | Si falta |
|---|---|---|
| `ANTHROPIC_API_KEY` | API de Claude (asistente) | El asistente responde con palabras clave |
| `RENIEC_API_TOKEN` | API de RENIEC (endpoint.pe) | El botón RENIEC avisa que falta el token; el resto funciona |
| `DENTOTACNA_CONEXION` | Cadena de conexión a Azure SQL | Se usa la cadena `DentoTacnaDB` de `App.config` (LocalDB) |

Ninguna de estas claves va en el código ni en GitHub. Después de un `setx` hay que reiniciar Visual Studio.
