# Asistente IA — registro de trabajo

**Responsable:** Gustavo
**Formulario:** `frmAsistente`
**Rama:** `integracion-tratamientos`

Este archivo registra, en orden, todo lo que se hace en el módulo del Asistente IA:
qué se decidió, qué archivos se tocaron y cómo se probó.

---

## Decisiones (27/11/2026)

| Tema | Decisión | Por qué |
|---|---|---|
| Proveedor de IA | **Claude Haiku 5.5** (`claude-haiku-5-5`), API de Anthropic | Muy barato (US$ 0.10 / 0.50 por millón de tokens de entrada / salida): todo el curso cuesta menos de US$ 1. Funciona igual en cualquier PC con internet |
| Descartado | Ollama (modelo local) | Habría que instalar el modelo en cada PC donde se pruebe o exponga |
| Cómo consulta los datos | *Tool use*: la IA elige entre herramientas de **solo lectura** escritas en C# | La IA nunca escribe SQL ni modifica datos; solo llama a funciones que leen las vistas |
| SDK | NuGet `Anthropic` (compatible con .NET Standard 2.0, sirve en .NET Framework 4.7.2) | SDK oficial |
| API key | Variable de entorno `ANTHROPIC_API_KEY`, nunca en el código ni en GitHub | Seguridad |
| Respaldo | Modo de **palabras clave** que lee la BD | Si no hay internet o API key, el asistente sigue funcionando |

## Plan por fases

1. **Fase 1 — sin IA:** procedimientos `USP_IA_*`, capas `clsAsistente_D` / `clsAsistente_N`,
   palabras clave leyendo la BD (ya no `DatosDemo`), historial en `ConsultaAsistente`.
2. **Fase 2 — con Haiku 5.5:** interfaz `IProveedorIA`, `ProveedorClaude` con las herramientas,
   llamadas asíncronas y manejo de errores (pasa a palabras clave si falla).
3. **Fase 3 — extras:** resumen del día en el panel, mensaje de WhatsApp para "Avisar".

---

## Fase 1 — Bitácora

### Paso 1. Revisión inicial
- `frmAsistente.cs` respondía con `DatosDemo` (datos fijos) usando `Contains("saldo")`, `"mañana"`, etc.
- Al abrir, el formulario ejecutaba dos preguntas de ejemplo ("citas mañana" y "saldo Castillo").
  Además el constructor `frmAsistente(nombre, iniciales)` llamaba dos veces a `ConversacionInicial()`.
- Las capas siguen el patrón de Tratamientos: Datos solo ejecuta procedimientos, Negocio arma la respuesta.

### Paso 2. Procedimientos `USP_IA_*` en `BaseDatos/DentoTacnaDB.sql` (sección 11)
Cada uno será una "herramienta" del asistente. Solo leen las vistas de la sección 10.

| Procedimiento | Parámetros | Devuelve | Lee de |
|---|---|---|---|
| `USP_IA_CitasPorFecha` | `@Fecha`, `@IdEstadoCita` (opcional) | Hora, paciente, teléfono, tratamiento, odontólogo, estado, recordatorio | `vw_Citas` |
| `USP_IA_BuscarPaciente` | `@Texto` | Hasta 10 pacientes (Id, HC, nombre). Busca por nombre, apellido, HC o documento | `Paciente` |
| `USP_IA_SaldoPaciente` | `@IdPaciente` | Filas del plan con saldo (tratamiento, pieza, total, a cuenta, saldo) | `vw_PlanSaldo` |
| `USP_IA_PacientesConSaldo` | — | Pacientes que deben, de mayor a menor | `vw_SaldoPaciente` |
| `USP_IA_Cobrado` | `@Fecha` | Total y N.° de pagos por método | `vw_Pagos` |
| `USP_IA_AlertasPaciente` | `@IdPaciente` | Texto de alertas de la anamnesis | `vw_AlertasPaciente` |
| `USP_IA_UltimaVisita` | `@IdPaciente` | Última atención (fecha, odontólogo, motivo, diagnóstico) | `vw_Atenciones` |
| `USP_IA_RegistrarConsulta` | `@IdUsuario`, `@Pregunta`, `@Respuesta` | — (guarda el historial) | escribe en `ConsultaAsistente` |

- `USP_IA_RegistrarConsulta` es la **única escritura**, y solo guarda el historial del chat.
- Se agregó al bloque del usuario de solo lectura `asistente_ia` el `GRANT EXECUTE` de estos 8 procedimientos.
- Usan `CREATE OR ALTER`: si ya tienen la base v2, basta con ejecutar la parte "Asistente IA" de la sección 11.
- `USP_IA_BuscarPaciente` compara con `COLLATE Latin1_General_CI_AI`, así "maria" encuentra a "María"
  (la intercalación por defecto distingue tildes).

### Paso 3. Entidad y Capa de Datos
| Archivo | Qué es |
|---|---|
| `CapaEntidad/clsRespuestaAsistente.cs` | La respuesta del asistente: `texto`, `tabla` opcional (fila 0 = encabezados) y `errorConexion` |
| `CapaDatos/clsAsistente_D.cs` | Un método por procedimiento (`mtdCitasPorFecha`, `mtdBuscarPaciente`, `mtdSaldoPaciente`, `mtdPacientesConSaldo`, `mtdCobrado`, `mtdAlertasPaciente`, `mtdUltimaVisita`, `mtdRegistrarConsulta`). Parámetros tipados y la conexión siempre se cierra en `finally` |

Las clases nuevas se registraron en `CapaEntidad.csproj`, `CapaDatos.csproj` y `CapaNegocio.csproj`.

### Paso 4. Capa de Negocio: `CapaNegocio/clsAsistente_N.cs`
**Consultas públicas.** `mtdCitasPorFecha`, `mtdBuscarPaciente`, `mtdSaldoPaciente`, etc. devuelven `DataTable`.
En la Fase 2 serán las **herramientas** que usará Haiku 5.5, sin escribir nada nuevo en la BD.

**`mtdResponder(pregunta, idUsuario)`**: el punto de entrada del formulario.
1. Normaliza la pregunta: minúsculas, sin tildes ni signos (`¿Cuánto se cobró?` → `cuanto se cobro`).
2. Detecta la fecha: `hoy`, `mañana`, `ayer`, `dd/mm` o `dd/mm/aaaa`.
3. Elige la consulta por palabras clave:

| Si la pregunta contiene | Consulta | Fecha por defecto |
|---|---|---|
| `confirm` | Citas "Sin confirmar" | hoy |
| `recordatorio` | Citas con recordatorio pendiente (sin las canceladas) | **mañana** |
| `cobr`, `recaud` | Cobrado por método de pago | hoy |
| `alergi`, `alerta` | Alertas de la anamnesis del paciente | — |
| `visita`, `vino` | Última atención del paciente | — |
| `saldo`, `debe`, `deuda` | Con apellido: saldo del paciente. Sin apellido: lista de pacientes que deben | — |
| `cita` o una fecha | Citas del día con conteo por estado | hoy |
| nada de lo anterior | Mensaje de ayuda con las palabras clave | — |

4. **Búsqueda del paciente:** quita las palabras de relleno ("saldo", "de", "la", "paciente", "qué"…), busca por la
   palabra más larga y se queda con quien tenga **todas** las palabras (`saldo maria castillo` → María Elena Castillo).
   Si hay varios, muestra la lista con su N.° de historia; si escriben `HC-00001` o un documento, busca tal cual.
5. **Errores:** si la BD falla (`SqlException`) o falta la cadena en `App.config`, no se cae: responde el motivo
   con `errorConexion = true`. La conexión se crea al primer uso para que el formulario abra aunque falte la cadena.
6. **Historial:** si hay `idUsuario`, guarda pregunta y respuesta (con la tabla en texto) en `ConsultaAsistente`.
   Si eso falla, la respuesta igual se muestra.

### Paso 5. Formulario `frmAsistente.cs`
- `Responder()` ya no usa `DatosDemo`: llama a `clsAsistente_N.mtdResponder()` y dibuja el texto y la tabla
  con las mismas burbujas de antes. **El diseño (`.Designer.cs`) no se tocó.**
- Al abrir solo muestra el saludo. Antes ejecutaba dos preguntas de ejemplo, y como el constructor
  llamaba dos veces a `ConversacionInicial()`, habrían sido 4 consultas a la BD al abrir.
- El panel "Estado" muestra **Conectado** (punto verde) o **Sin conexión a la BD** (punto rojo) según la última respuesta.
- Cursor de espera mientras consulta.
- `idUsuario` queda en `null`: el login todavía usa usuarios de prueba (`DatosDemo.Usuarios`), así que
  **aún no se guarda historial**. Cuando el login valide contra `dbo.Usuario`, basta con pasar el Id al formulario.

### Paso 6. Pruebas
1. **Compilación:** la solución compila sin errores ni advertencias nuevas (MSBuild, Debug).
2. **Script:** `DentoTacnaDB.sql` completo se ejecutó sin errores en una base temporal de LocalDB.
3. **Prueba de punta a punta:** un programa de consola llamó a `clsAsistente_N.mtdResponder()` con datos de prueba
   de hoy y mañana (4 pacientes, 8 citas, 5 filas de plan, 3 pagos, anamnesis y atenciones). Resultados:

| Pregunta | Respuesta (resumen) |
|---|---|
| `citas hoy` / `¿Qué citas tengo hoy?` | "Hoy hay 4 citas: 2 sin confirmar, 1 confirmada y 1 atendida." + tabla |
| `citas mañana` | "Mañana, sábado 28/11, hay 4 citas: 3 programadas y 1 cancelada." + tabla |
| `sin confirmar` / `¿Qué pacientes no han confirmado?` | 2 pacientes con hora, teléfono y tratamiento |
| `recordatorios pendientes` | 2 de 4 citas de mañana sin recordatorio (no cuenta la cancelada) |
| `cobrado hoy` / `¿Cuánto se cobró hoy?` | "S/ 2 050.00 en 3 pagos" + tabla por método |
| `saldo` / `¿Qué pacientes tienen saldo pendiente?` | 2 pacientes, total S/ 3 065.00 |
| `saldo Castillo` | Hay 2 Castillo: pide elegir y muestra sus N.° de historia |
| `saldo maria castillo` / `saldo HC-00001` | Saldo S/ 1 065.00 con el detalle de cada fila del plan |
| `¿cuánto debe Joaquín?` | S/ 2 000.00 (implante con S/ 1 500.00 a cuenta) |
| `alergias` | "¿De qué paciente?" |
| `alergias María Elena` | "hipertensión arterial · alergia a medicamento (Penicilina)" |
| `alergias Pedro` | No tiene alertas |
| `última visita castillo ugarte` | 05/11/2026, motivo, pieza, diagnóstico y procedimiento |
| `ultima visita Carmen` | Todavía no tiene atenciones |
| `saldo Gonzales` | No encontró pacientes |
| `citas 01/01/2020` | "El miércoles 01/01/2020 no hay citas registradas." |
| `hola` / `1=1; DROP TABLE Paciente --` | Mensaje de ayuda. El texto nunca se ejecuta como SQL: solo va como parámetro |

   Las 24 preguntas quedaron en `ConsultaAsistente` (prueba con `idUsuario = 1`). La base temporal se borró.
4. **Sin base de datos:** con una cadena que apunta a una base inexistente, el asistente no se cae y responde
   "No pude conectarme a la base de datos…" con `errorConexion = true`.
5. **Corrección encontrada en la prueba:** faltaba la coma en "Mañana, sábado 28/11**,** hay…". Corregido.

### Paso 7. Primera prueba dentro de la app: "Sin conexión a la BD"
Al abrir `frmAsistente` y preguntar "saldo maria castillo", el asistente respondió el error 40 de *Named Pipes*
(sin caerse, como estaba previsto). Causas encontradas en la PC de Gustavo:
1. `App.config` usaba `Data Source=.` (SQL Server completo), pero en esa PC solo está **LocalDB**.
2. La instancia `MSSQLLocalDB` tenía un proceso `sqlservr.exe` huérfano: `sqllocaldb info` la mostraba "Detenida"
   y no aceptaba conexiones. Se cerró ese proceso con `sqllocaldb stop MSSQLLocalDB -k` y se volvió a iniciar.
3. La base `DentoTacnaDB` no existía en LocalDB. Se creó y se ejecutó `DentoTacnaDB.sql` (26 tablas, 8 `USP_IA_*`).

Cambios:
- `App.config`: la cadena apunta a `Data Source=(localdb)\MSSQLLocalDB` y la opción LocalDB se agregó a la lista
  del comentario. Quien use SQL Server completo debe volver a poner `Data Source=.` en su PC.
- Se cargaron datos de prueba (los mismos de la prueba del Paso 6) para poder consultar.

Verificación: la prueba de consola con la `.exe.config` de la app respondió bien las 24 preguntas contra la base local.
Las filas de historial que dejó la prueba se borraron.

Commit de la Fase 1: `373c394` (sin `App.config`, para no cambiar la conexión de los compañeros).

---

## Fase 2 — Bitácora (28/11/2026)

### Paso 1. Paquete NuGet `Anthropic` 13.14.0 en `CapaNegocio`
- Se agregó como `PackageReference` en `CapaNegocio.csproj` (Visual Studio lo restaura solo al compilar).
  El proyecto principal sigue con `packages.config` (Guna.UI2); no se mezclan los dos formatos en el mismo proyecto.
- `CapaNegocio.csproj` pasó a `<LangVersion>latest</LangVersion>`: el SDK usa propiedades `required` (C# 11).
- El SDK trae sus dependencias (`System.Text.Json`, `System.Memory`, etc.), que se copian al `bin` de la app.

### Paso 2. `IProveedorIA` y `ProveedorClaude` (CapaNegocio)
| Archivo | Qué es |
|---|---|
| `IProveedorIA.cs` | Interfaz: `Nombre`, `ResponderAsync(pregunta)`, `Reiniciar()`. Si algún día se cambia de IA, se escribe otra clase con esta interfaz |
| `ProveedorClaude.cs` | Claude Haiku 5.5 (`claude-haiku-5-5`) con *tool use*, effort `low`, máx. 4096 tokens de salida |

**Herramientas** (cada una llama a una consulta pública de `clsAsistente_N`, que ya existía en la Fase 1):

| Herramienta | Parámetros | Consulta |
|---|---|---|
| `citas_del_dia`       | `fecha` (AAAA-MM-DD)  | `mtdCitasPorFecha` |
| `buscar_paciente`     | `texto`               | `mtdBuscarPaciente` |
| `saldo_paciente`      | `id_paciente`         | `mtdSaldoPaciente` |
| `pacientes_con_saldo` | —                     | `mtdPacientesConSaldo` |
| `cobrado_del_dia`     | `fecha`               | `mtdCobrado` |
| `alertas_paciente`    | `id_paciente`         | `mtdAlertasPaciente` |
| `ultima_visita`       | `id_paciente`         | `mtdUltimaVisita` |

**Cómo responde una pregunta** (ciclo de herramientas, máx. 8 vueltas):
1. Envía la pregunta, las instrucciones del sistema (con la fecha de hoy) y las 7 herramientas.
2. Si Claude pide herramientas, las ejecuta en la BD y le devuelve los resultados en un solo mensaje.
   Si una falla (parámetro inválido, BD caída), se devuelve con `is_error` y Claude lo explica.
3. Cuando Claude ya no pide herramientas, su texto es la respuesta final.

**Detalles:**
- **Datos mínimos:** a la IA solo le llegan las columnas de los `USP_IA_*`, sin `IdCita` ni `IdEstadoCita`.
  Nunca se envían el DNI, la dirección ni la anamnesis completa (solo el texto de alertas cuando se pregunta por ellas).
- **Memoria de la conversación:** guarda los mensajes completos para entender preguntas de seguimiento ("¿y sus alergias?").
  "Borrar conversación" la reinicia; a los 40 mensajes empieza de nuevo sola.
- **Respuesta para el chat:** si Claude responde con una tabla Markdown, se separa del texto y se dibuja con la misma
  tabla del chat de la Fase 1. Se quitan las negritas y los títulos.
- **TLS:** si la PC no tiene activado TLS 1.2, se activa (la API de Anthropic lo exige).
- Si Claude rechaza la pregunta (`stop_reason = refusal`), se responde "No puedo responder esa consulta.".

### Paso 3. `clsAsistente_N` decide qué usar
- `mtdResponderAsync(pregunta, idUsuario)`: si la PC tiene la variable `ANTHROPIC_API_KEY`, responde Claude.
  Si no hay key o la IA falla, responde con palabras clave y explica el motivo en `avisoIA`:

| Error del SDK | Aviso |
|---|---|
| `AnthropicUnauthorizedException` | La API key de Anthropic no es válida |
| `AnthropicRateLimitException` | Se alcanzó el límite de uso de la IA |
| `AnthropicIOException` / `HttpRequestException` | No hay conexión a internet |
| `TaskCanceledException` | La IA tardó demasiado en responder |
| otra `AnthropicException` | La IA no está disponible (detalle) |

- `mtdResponder()` (síncrono, solo palabras clave) se mantiene igual que en la Fase 1.
- `mtdModo()` devuelve "Claude Haiku 5.5" o "Palabras clave". `mtdReiniciarConversacion()` limpia la memoria.
- `clsRespuestaAsistente` ganó `usoIA` y `avisoIA`.

### Paso 4. Formulario `frmAsistente.cs`
- La respuesta es **asíncrona** (`async/await`): la ventana no se congela mientras la IA piensa.
  Mientras tanto aparece la burbuja "Escribiendo…" y se desactiva "Enviar".
- El subtítulo y el saludo cambian según el modo: con IA invita a preguntar con sus palabras.
- El panel Estado muestra "Conectado · Claude Haiku 5.5" o "Conectado · Palabras clave".
- Si la IA falló, la respuesta termina con "(Respondí con palabras clave: motivo)".
- El diseño (`.Designer.cs`) no se tocó.

### Paso 5. Problema encontrado: DLL que no se copiaban
`Anthropic.dll` pide `System.Diagnostics.DiagnosticSource` **8.0.0.0** y `System.Net.ServerSentEvents` **10.0.0.0**,
pero el paquete trae las versiones **x.0.0.1**. MSBuild exige la versión exacta, así que no las copiaba al `bin`
de la app y, al crear el cliente, la app se habría caído con `FileNotFoundException`.
**Solución:** en `PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA.csproj` se agregaron referencias directas a esas dos
DLL (desde `CapaNegocio\bin\$(Configuration)`). Ahora se copian y MSBuild genera solo el `bindingRedirect`.

### Paso 6. Pruebas (todas con las DLL y la `.exe.config` reales de la app)
1. **Compilación:** la solución compila sin errores (MSBuild, Debug, con `-restore`).
2. **Sin API key:** modo "Palabras clave", respuestas iguales a la Fase 1.
3. **Key falsa:** la API responde 401 y el asistente contesta con palabras clave más el aviso "La API key de Anthropic no es válida.".
4. **Ciclo completo con un servidor simulado** (`ANTHROPIC_BASE_URL` apuntando a un servidor local que responde como la API):
   Claude pide `buscar_paciente("Joaquín")` → `saldo_paciente(4)` + `alertas_paciente("x")`. Se verificó que:
   - se ejecutan contra la BD real y los resultados vuelven como `tool_result` en un solo mensaje;
   - el `id_paciente` inválido vuelve con `is_error = true` sin romper el ciclo;
   - el razonamiento (`thinking` con su firma) se reenvía tal cual;
   - modelo `claude-haiku-5-5`, effort `low`, 7 herramientas con su esquema;
   - la tabla Markdown final se separa del texto y se quitan las negritas.
5. **Fase 1 sin cambios:** las 24 preguntas de palabras clave responden igual (solo cambian las de "hoy" y "mañana",
   porque los datos de prueba se cargaron el 27/11).

**No probado todavía:** una pregunta real a Claude (falta la API key) y el formulario abierto en la app con IA.

### Cómo activar la IA en una PC
1. Crear una API key en console.anthropic.com (con crédito cargado).
2. Guardarla como variable de entorno de Windows (una sola vez por PC):
   `setx ANTHROPIC_API_KEY "sk-ant-..."`
3. Cerrar y volver a abrir Visual Studio para que tome la variable.
Sin este paso el asistente funciona igual, pero con palabras clave.

### Paso 7. Primera prueba real en la app (28/11/2026)
- Se creó la API key en console.anthropic.com con la opción **"En otro lugar"** (clave de API). Las otras opciones
  ("Tu propia computadora", nube, CI) inician sesión con la CLI `ant` y solo servirían en esa PC.
- Se guardó con `setx ANTHROPIC_API_KEY` y se reinició Visual Studio. El subtítulo pasó a "· Claude Haiku 5.5".
- Preguntas reales: "cobrado hoy" respondió "No se registraron pagos hoy (28/11/2026)" (correcto: los pagos de prueba
  son del 27/11). "Dame una lista de todos los pacientes" respondió que no tiene esa herramienta y ofreció las que sí tiene,
  sin inventar datos. El panel Estado mostró "Conectado · Claude Haiku 5.5".

### Paso 8. Qué puede y qué no puede consultar (con las 7 herramientas)
- **Puede:** citas de un día, buscar pacientes, saldos, quiénes deben, cobrado de un día, alertas y última visita.
  También combinar varias en una pregunta, recordar la conversación y entender fechas en palabras ("el viernes").
- **Nunca podrá (por diseño):** crear, mover, confirmar o cancelar citas, registrar pagos o cambiar fichas.
  No tiene ninguna herramienta que escriba.
- **No podía (sin herramienta):** listas completas de pacientes, citas de varios días, historial completo, plan completo,
  agenda por odontólogo y reportes del mes. Esto llevó a la Fase 2.1.
- **Restringido a propósito:** DNI, dirección, responsable e imágenes (radiografías) no se envían a la IA,
  para mandar el mínimo de datos de pacientes a un servicio externo.
- **Para después:** odontograma y consentimientos tienen tablas en la BD, pero ningún módulo de la app guarda ahí todavía
  (Pacientes sigue con `DatosDemo`). Se agregarán cuando ese módulo esté conectado.

Commit de la Fase 2: `ea3f0da` (sin `App.config` ni `frmPagos`). Antes del commit se revisó el diff:
no contiene API keys (solo el ejemplo `sk-ant-...` de la documentación), contraseñas ni cadenas de conexión con usuario,
y `bin/` y `obj/` están en `.gitignore`.

---

## Fase 2.1 — Bitácora: 5 herramientas nuevas (28/11/2026)

### Paso 1. Procedimientos en `BaseDatos/DentoTacnaDB.sql` (sección 11, "Asistente IA")
| Procedimiento | Parámetros | Devuelve | Lee de |
|---|---|---|---|
| `USP_IA_CitasPorRango` | `@Desde`, `@Hasta`, `@Odontologo` (opcional) | Fecha, hora, paciente, tratamiento, odontólogo y estado. El odontólogo se busca por nombre sin distinguir tildes | `vw_Citas` |
| `USP_IA_CobradoPorRango` | `@Desde`, `@Hasta` | Pagos e importe por método | `vw_Pagos` |
| `USP_IA_HistorialAtenciones` | `@IdPaciente` | Últimas 10 atenciones | `vw_Atenciones` |
| `USP_IA_PlanPaciente` | `@IdPaciente` | Todas las filas del plan (sin canceladas) con estado, total, a cuenta, saldo y si firmó | `vw_PlanSaldo` |
| `USP_IA_Estadisticas` | `@Desde`, `@Hasta` | Una sola tabla `Indicador | Detalle | Cantidad | Importe`: citas por estado, citas por odontólogo, tratamientos agendados (sin canceladas), cobrado por método y pacientes nuevos | `vw_Citas`, `vw_Pagos`, `Paciente` |

- Todos son de solo lectura y usan `CREATE OR ALTER`. **Para tenerlos en una base que ya existe, basta con ejecutar
  la parte "Asistente IA" de la sección 11** (no hace falta recrear la base).
- Se agregó su `GRANT EXECUTE` al bloque del usuario de solo lectura `asistente_ia`.

### Paso 2. Capas
- `CapaDatos/clsAsistente_D.cs`: `mtdCitasPorRango`, `mtdCobradoPorRango`, `mtdHistorialAtenciones`, `mtdPlanPaciente`,
  `mtdEstadisticas` (parámetros tipados; odontólogo vacío = `NULL`).
- `CapaNegocio/clsAsistente_N.cs`: los mismos métodos públicos y **validación de rangos** (`ValidarRango`):
  la fecha final no puede ser anterior a la inicial, citas hasta **31 días** (`MaxDiasCitas`) y reportes hasta
  **366 días** (`MaxDiasReportes`). Si no se cumple lanza `ArgumentException`, que vuelve a la IA como `is_error`
  (y no se confunde con un error de conexión a la BD).

### Paso 3. Herramientas en `ProveedorClaude.cs` (ahora son 12)
| Herramienta | Parámetros | Para preguntas como |
|---|---|---|
| `citas_rango` | `desde`, `hasta`, `odontologo` (opcional) | ¿Cómo está la semana? · ¿Qué tiene el Dr. Quispe mañana? |
| `cobrado_rango` | `desde`, `hasta` | ¿Cuánto se cobró este mes? |
| `historial_atenciones` | `id_paciente` | ¿Qué se le ha hecho a Castillo Ugarte? |
| `plan_tratamiento` | `id_paciente` | ¿Qué tratamientos tiene pendientes María Elena? |
| `estadisticas` | `desde`, `hasta` | ¿Qué tratamiento se agendó más en noviembre? · ¿Cuántos pacientes nuevos hubo? |

- El asistente de herramientas ahora acepta **parámetros opcionales** (el 4.° dato de cada parámetro indica si es obligatorio).
- Instrucción nueva del sistema: para períodos usar las herramientas de rango; "esta semana" = lunes a domingo y
  "este mes" = del día 1 al último día.
- `citas_del_dia` se mantiene: es la única que trae teléfono y recordatorio (para confirmar citas).

### Paso 4. Pruebas
1. **Procedimientos en la base local:** se aplicaron solo los 5 nuevos (sin recrear la base). Resultados con los datos de prueba:
   - estadísticas de noviembre: 8 citas (3 programadas, 2 sin confirmar, 1 atendida, 1 cancelada, 1 confirmada),
     Quispe 5 y Paredes 2 (sin canceladas), cobrado S/ 2 050.00 y 4 pacientes nuevos;
   - semana 23–29/11 de "quispe": sus 5 citas;
   - plan de María Elena: 4 filas, incluida la endodoncia ya pagada (saldo 0) que `saldo_paciente` no muestra.
2. **Compilación:** la solución compila sin errores.
3. **Ciclo completo con el servidor simulado:** se pidieron las 5 herramientas en una sola respuesta, más dos casos borde:
   - las 5 devolvieron datos reales de la BD en un solo mensaje de `tool_result`;
   - `citas_rango` del 01/11 al 10/12 (40 días) volvió con `is_error = true`: "El rango no puede pasar de 31 días.";
   - `citas_rango` con `odontologo` vacío trajo las citas de todos los odontólogos;
   - la petición declara las 12 herramientas y en `citas_rango` solo `desde` y `hasta` son obligatorios.

**No probado todavía:** preguntas reales a Claude con las herramientas nuevas (requiere abrir la app con la API key).

---

## 08/12/2026 — Código del asistente comentado por bloques

- Todos los archivos del asistente tienen comentarios cortos para explicarlos en la exposición: `clsRespuestaAsistente`, `clsAsistente_D`, `IProveedorIA`, `clsAsistente_N`, `ProveedorClaude` y `frmAsistente`.
- Estilo: una línea al inicio de cada método (qué hace) y una antes de cada bloque (crear la burbuja, poner la tabla, avisar si la IA falló, etc.).
- Solo comentarios, sin cambios de lógica. Compila sin errores.

---

## Pendientes

- [x] Base local creada en LocalDB y conexión corregida (Fase 1, Paso 7).
- [x] **Fase 2:** NuGet `Anthropic`, `IProveedorIA`, `ProveedorClaude`, llamada asíncrona y respaldo a palabras clave.
- [x] API key configurada y primeras preguntas reales en la app (Fase 2, Paso 7).
- [x] **Fase 2.1:** citas por rango y por odontólogo, cobros por período, historial, plan completo y estadísticas.
- [ ] Probar en la app las preguntas de la Fase 2.1 con Claude.
- [ ] Avisar al equipo que ejecuten la parte "Asistente IA" de la sección 11 del script en su base.
- [ ] Odontograma y consentimientos como herramientas, cuando el módulo de Pacientes guarde en la BD.
- [ ] Pasar `idUsuario` al formulario cuando el login valide contra `dbo.Usuario` (para guardar historial).
- [ ] Opcional: conectar el asistente con el usuario de solo lectura `asistente_ia` (segunda cadena de conexión).
- [ ] **Fase 3:** resumen del día en el panel, mensaje de WhatsApp para "Avisar".
