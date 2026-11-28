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

---

## Pendientes

- [x] Base local creada en LocalDB y conexión corregida (Paso 7). Falta volver a mirar el formulario en la app.
- [ ] Pasar `idUsuario` al formulario cuando el login valide contra `dbo.Usuario` (para guardar historial).
- [ ] **Fase 2:** paquete NuGet `Anthropic`, `IProveedorIA`, `ProveedorClaude` con Haiku 5.5 usando las consultas
      públicas de `clsAsistente_N` como herramientas, llamadas asíncronas y respaldo a palabras clave.
- [ ] Opcional: conectar el asistente con el usuario de solo lectura `asistente_ia` (segunda cadena de conexión).
