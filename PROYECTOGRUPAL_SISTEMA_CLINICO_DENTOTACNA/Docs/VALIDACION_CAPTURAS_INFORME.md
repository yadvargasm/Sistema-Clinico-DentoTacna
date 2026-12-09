# Validación de capturas para el informe general — 07/12/2026

Revisé las 272 capturas entregadas y las comparé con el proyecto real (8 formularios, las 3 capas y la Function del webhook) y con `INFORME_CAPTURAS.md`.

**Origen de las capturas:**

| Archivo | Cantidad | Código usado aquí |
|---|---|---|
| `Capturas IA.docx` | 132 | IA1 … IA132 (en el orden del Word) |
| `CAPS PASARELA DE PAGOS.docx` | 84 | P1 … P84 (en el orden del Word) |
| `Capturas.rar` | 56 | R1 … R56 (por hora de la captura) |

**Conclusión general:** el **código** está casi completo en todos los módulos. Lo que más falta son las **ejecuciones**: Citas, Atenciones y el Panel principal no tienen ninguna, y Pacientes, Login, Mantenimiento y Asistente tienen muy pocas.

---

## ⚠ 0. Corregir antes de usar (datos sensibles)

| Captura | Problema | Qué hacer |
|---|---|---|
| **R56** (`clsReniec_N.cs`) | Se lee completo el token de RENIEC: `TOKEN = "ep_live_…"` | Tapar el valor antes de pegarla. **Además el token está fijo en el código** (`CapaNegocio/clsReniec_N.cs:14`), así que conviene revocarlo en endpoint.pe y pasarlo a una variable de entorno, como se hizo con Mercado Pago. |
| **P84** (variables de entorno de Yadhira) | Se leen el inicio del `MERCADOPAGO_ACCESS_TOKEN` (`APP_USR-2423…`) y la cadena de Azure con servidor y `User ID` | Tapar los dos valores o volver a tomarla mostrando solo los nombres. |
| **R53** (endpoint.pe) | Muestra el correo personal de Jesús | Tapar el correo. |
| **P55–P66** (celular) | Nombre completo de Yadhira y parte de su celular | Tapar si el informe se va a publicar. |

---

## 1. Arquitectura, base de datos y conexión

| Debe aparecer | Estado | Capturas |
|---|---|---|
| Creación de los proyectos de las capas | ✅ | R1, R2, R3 (CapaEntidad, CapaDatos, CapaNegocio) |
| Creación del proyecto Windows Forms | ❌ Falta | — (opcional: puede bastar con mencionarlo) |
| Explorador de soluciones con los 4 proyectos | ✅ | IA1, IA2 |
| Referencias entre proyectos | ✅ | IA3–IA6 |
| `clsConexion` | ✅ | IA7, IA8 (R42 es repetida) |
| `App.config` | ✅ | IA9 |
| SSMS: tablas, vistas y procedimientos | ✅ | IA10, IA11, IA12 |
| Diagrama de la BD | ⚠ Ilegible | IA13, IA14: a ese tamaño no se leen las tablas. Tomar el diagrama por partes (Pacientes/Citas/Atención y Pagos) con más zoom. |
| Compilación correcta ("4 correctos, 0 erróneos") | ❌ Falta | — |

---

## 2. Login y roles (`frmLogin`)

| Debe aparecer | Estado | Capturas |
|---|---|---|
| Diseño | ✅ | IA128 (R4 es el mismo diseño) |
| `frmLogin.cs` | ✅ | R5, R6, R7 |
| `SesionUsuario` y `RolUsuario` | ✅ | R24 |
| `clsAcceso_N` (hash PBKDF2, `ExigirRol`) | ✅ | R30, R31, R32 (R43–R45 son repetidas) |
| `clsAcceso_D` | ✅ | R40, R41 |
| SQL `USP_ListarRoles`, `USP_AccesoBuscar`, `USP_AccesoRegistrar` | ✅ | R52 |
| `frmPrincipal.ConfigurarMenuPorRol()` | ❌ Falta | El código que oculta botones según el rol |
| **Ejecución:** ingreso correcto | ❌ Falta | — |
| **Ejecución:** usuario o clave incorrectos | ❌ Falta | R4/IA128 son el diseño, no una prueba real |
| **Ejecución:** menú distinto por rol | ⚠ Parcial | Hay pantallas como Administrador (R8) y Recepcionista (P53), pero sin compararlas. Falta una con Odontólogo. |

---

## 3. Mantenimiento (`frmMantenimiento`)

| Debe aparecer | Estado | Capturas |
|---|---|---|
| Diseño | ✅ | IA129 |
| Entidades `clsOdontologo`, `clsTratamiento` | ✅ | R22, R23 |
| Negocio `clsEspecialidad_N`, `clsOdontologo_N`, `clsTratamiento_N` | ✅ | R25–R29 |
| Datos `clsEspecialidad_D`, `clsOdontologo_D`, `clsTratamiento_D` | ✅ | R33–R39 |
| SQL de especialidades, odontólogos, tratamientos y usuarios | ✅ | R46–R51 |
| Código del formulario (carga, guardar, desactivar, `KeyPress`) | ✅ | R11–R21 |
| Ejecución: las 3 pestañas con datos | ✅ | R8, R9, R10 |
| **Ejecución:** guardar con mensaje de éxito | ❌ Falta | — |
| **Ejecución:** N.° COP o tratamiento repetido | ❌ Falta | — |
| **Ejecución:** desactivar con su confirmación | ❌ Falta | — |
| **Ejecución:** crear un usuario y que entre con esa cuenta | ❌ Falta | — |

---

## 4. Pacientes (`frmPacientes`)

### Código: completo

- Entidades: `clsPaciente`, `clsPrograma`, `clsTipoDocumento` (IA15–IA17), anamnesis (IA18), `clsRespuestaReniec` (R55).
- Datos: `clsPaciente_D` (IA19–IA27).
- Negocio: `clsPaciente_N` (IA28–IA36), `clsReniec_N` (R56, **tapar el token**).
- SQL: `USP_BuscarPacientes` (IA37), `USP_AgregarDetallePlan` (IA38).
- Formulario: IA39–IA69 (datos, RENIEC, guardar, baja, anamnesis, odontograma, consentimiento, plan, evolución, `KeyPress`).

**Faltan en código:**
- `CapaEntidad/clsPlanDetalle.cs` (en `INFORME_CAPTURAS.md` va con la anamnesis, pero no está).
- `CapaEntidad/clsAtencion.cs`.

**Legibilidad:** IA44, IA51, IA54 e IA58 tienen demasiadas líneas para su tamaño y en el Word no se van a leer. Conviene partirlas en dos.

### Ejecución

| Debe aparecer | Estado | Capturas |
|---|---|---|
| Diseño | ✅ | IA130 (solo la pestaña Datos personales) |
| Ficha con un paciente abierto | ✅ | IA70 |
| Consulta a RENIEC | ✅ | IA71, R54 |
| Página de la API key de RENIEC | ✅ | R53 (tapar correo) |
| Registrar paciente con N.° de historia | ✅ | IA72, IA73 |
| Pestaña Anamnesis | ⚠ Sin alerta | IA74 tiene todas las respuestas en NO. Falta una con SÍ y la **alerta roja** arriba (es la captura imprescindible 2.14). |
| Plan de tratamiento | ✅ | IA75 |
| Evolución | ✅ | IA76 |
| Búsqueda por DNI, por nombre y por N.° de historia | ❌ Falta | — |
| Validación: DNI de 7 dígitos o documento repetido | ❌ Falta | — |
| Menor de edad: recuadro del responsable | ❌ Falta | — |
| Dar de baja con confirmación | ❌ Falta | — |
| Anamnesis: SÍ sin detalle, y su mensaje | ❌ Falta | — |
| Plan con pieza 19 (rechazo FDI) | ❌ Falta | — |
| Pestaña Odontograma | ❌ Falta | Hay código (IA54–IA60) pero ninguna ejecución. El botón Guardar solo avisa y no guarda: no presentarlo como guardado en la BD. |
| Pestaña Consentimiento y su vista de impresión | ❌ Falta | Hay código (IA61–IA63). Igual que el odontograma, todavía no guarda. |
| Pestaña Imágenes | ❌ Falta | Decidir si se documenta o se deja como pendiente. |

---

## 5. Citas (`frmCitas`)

### Código: completo

- SQL: `fn_CrucesCita` (IA77) y `USP_RegistrarCita` con `sp_getapplock` (IA78).
- Negocio `clsCita_N` (IA79–IA82), entidad `clsCita`/`clsEstadoCita` (IA83, IA84), datos `clsCita_D` (IA85–IA87).
- Formulario (IA88–IA92).
- Diseño (IA126).

### Ejecución: **no hay ninguna**

Faltan todas (de `INFORME_CAPTURAS.md`, sección 3):

1. Formulario con la lista del día.
2. Registrar una cita, con el mensaje de éxito.
3. **Cruce de horario del odontólogo**, con el mensaje "X ya tiene una cita de HH:mm a HH:mm…". Es la captura más importante de Citas.
4. Cruce del paciente con otro odontólogo.
5. Reprogramar, con su confirmación.
6. Cancelar, con la confirmación y el estado "Cancelada".
7. Registrar otra cita en el horario que se liberó.
8. Filtros por fecha, odontólogo y estado, y uno sin fecha.
9. Intentar pasar una cita a "Atendida" desde Citas.
10. Cita con fecha u hora pasada.

---

## 6. Atenciones

### Código

| Debe aparecer | Estado | Capturas |
|---|---|---|
| SQL `USP_RegistrarAtencion` (INSERT + UPDATE en una transacción) | ✅ | IA93 |
| `clsAtencion_N` | ✅ | IA94, IA95 |
| `btnAgregarAtencion_Click` | ✅ | IA96 (IA67 es la misma) |
| `clsAtencion_D` | ❌ Falta | — |

### Ejecución: casi no hay

IA76 muestra la sección "Nueva atención" a medio llenar. Faltan:

1. **Antes:** la cita en Citas con estado "Programada" o "Confirmada".
2. Nueva atención con todos los datos llenos.
3. El aviso "Atención registrada y cita marcada como atendida", con la fila nueva.
4. **Después:** la misma cita como "Atendida". Las capturas 1, 3 y 4 juntas prueban el requisito.
5. Atención "Sin cita (atención directa)".
6. (Opcional) SSMS: `SELECT * FROM Atencion` y la cita con `IdEstadoCita = 5`.

---

## 7. Panel principal (`frmPrincipal`)

### Código

| Debe aparecer | Estado | Capturas |
|---|---|---|
| `clsPanel_N` | ✅ | IA97, IA98 |
| `CargarPanelPrincipal` | ✅ | IA99 |
| SQL `USP_PanelIndicadores` | ❌ Falta | Está en la lista de `INFORME_CAPTURAS.md` (5.1) |
| `clsPanel_D` y `CapaEntidad/clsPanel.cs` | ❌ Falta | — |
| Navegación: `AbrirFormulario` y los botones del menú | ❌ Falta | — |

### Ejecución: **no hay ninguna**

IA132 es el **diseño** con datos de ejemplo de `DatosDemo.cs`, no el sistema funcionando. Faltan:

1. **Panel completo con datos reales** (la captura principal).
2. Acercamiento a los indicadores.
3. Acercamiento al próximo paciente con sus alertas.
4. "Marcar atendida", que abre Pacientes › Evolución.
5. Volver al panel y ver que sube el indicador de atendidas.
6. "Avisar": WhatsApp con el mensaje listo (tapar el número).
7. La pregunta "¿Se envió el recordatorio?" y la fila en "Enviado".
8. Doble clic o "Reprogramar", que abre Citas.

---

## 8. Asistente IA (`frmAsistente`)

### Código: completo

`IProveedorIA` (IA100), `ProveedorClaude` (IA101–IA107), `clsAsistente_N` (IA108–IA118), `clsAsistente_D` (IA119–IA121), SQL `USP_IA_*` (IA122), paquete NuGet `Anthropic` (IA123) y diseño (IA125).

**Faltan en código:**
- La tabla `ConsultaAsistente` (historial del chat).
- La variable de entorno `ANTHROPIC_API_KEY`, mostrando **solo el nombre**.

### Ejecución

| Debe aparecer | Estado | Capturas |
|---|---|---|
| Modo "Claude Haiku 5.5" visible | ✅ | IA124 (se ve en el subtítulo) |
| Consulta de pagos de un día | ✅ | IA124, P67 |
| Plan y saldo de un paciente | ✅ | IA124 (Joaquín Mamani) |
| "¿Qué citas hay hoy?" | ❌ Falta | — |
| **Pedirle que cancele o modifique algo, y que se niegue** | ❌ Falta | Es una de las imprescindibles (6.13) |
| Sin API key o sin internet: modo palabras clave | ❌ Falta | — |
| (Opcional) `SELECT TOP 10 * FROM ConsultaAsistente` | ❌ Falta | — |

IA124 tiene tres respuestas en una sola captura y queda pequeña. Conviene una captura por pregunta.

---

## 9. Pagos y pasarela (`frmPagos`, `frmCobroQR`, Webhook)

### Código: completo en C#

- Datos `clsPago_D` (P1–P4).
- Entidades `clsPago`, `clsPagoDetalle`, `clsCargoPendiente`, `clsMetodoPago`, `clsCobroQR`, `clsEstadoCobro` (P5–P10).
- Negocio `clsMercadoPago` (P11–P17) y `clsPago_N` (P18–P25).
- `frmPagos` (P26–P41) y `frmCobroQR` (P42–P51).
- Diseños: IA131 (Pagos), IA127 (Cobro QR).

**Faltan en código:**
- SQL de pagos: `USP_RegistrarPago`, `USP_RegistrarPagoDetalle`, `USP_CargosPendientes`, `USP_RegistrarCobroPendiente`, la vista `vw_Pagos`. P78–P80 muestran consultas de prueba, no los procedimientos.
- **Código de la Function**: `WebhookMercadoPago/FuncionWebhook.cs`. P73 solo muestra el `function.metadata`, no la lógica que recibe el aviso, verifica la firma y guarda el pago.
- Paquete NuGet `QRCoder`.

### Ejecución y nube

| Debe aparecer | Estado | Capturas |
|---|---|---|
| Documentación de la API | ✅ | P52 |
| Cobro con QR desde el sistema | ✅ | P53, P54 |
| Pago desde el celular (Mercado Pago / Yape / PagoEfectivo) | ✅ | P55–P66 |
| Pago consultado por el asistente | ✅ | P67 |
| Azure: Function, SQL, firewall, variables | ✅ | P68–P77 |
| Datos en la BD después del pago | ✅ | P78–P80 |
| Webhook configurado y notificaciones entregadas | ✅ | P81–P83 |
| Variables de entorno locales | ⚠ Tapar | P84 |
| **"¡Pago recibido!" en `frmCobroQR`** | ❌ Falta | Cierra la prueba: el sistema detecta el pago solo |
| **Pago manual** (efectivo o Yape) con el recibo R-000xxx | ❌ Falta | — |
| Pago a cuenta (parcial) y el saldo que queda | ❌ Falta | — |
| Validación: monto menor al total, o sin N.° de operación | ❌ Falta | — |
| El plan del paciente con la fila "Pagado" después del cobro | ❌ Falta | Une Pagos con Pacientes |

---

## 10. Capturas repetidas (usar solo una)

| Repetidas | Usar |
|---|---|
| R42 / IA7–IA8 (`clsConexion`) | IA7–IA8 |
| R43–R45 / R30–R32 (`clsAcceso_N`) | R30–R32 |
| R4 / IA128 (diseño del login) | IA128 |
| IA67 / IA96 (`btnAgregarAtencion_Click`) | IA96, en la sección Atenciones |

---

## 11. Lista para tomar las capturas (por prioridad)

**Antes de empezar:** crear 3 o 4 citas para hoy y 2 para mañana, con pacientes distintos y al menos una "Sin confirmar". Sin esto, el panel sale vacío.

### Imprescindibles

1. Citas: lista del día, registrar y el **mensaje de cruce de horario**.
2. Atenciones: la cita **antes** (Programada), el aviso al registrar y la cita **después** (Atendida).
3. **Panel principal completo** con datos reales.
4. Pacientes: anamnesis con SÍ y la **alerta roja**; búsqueda por DNI.
5. Asistente: pedirle que cancele una cita y que **se niegue**.
6. Login: ingreso correcto e incorrecto.
7. Pagos: "**¡Pago recibido!**" en `frmCobroQR` y un pago manual con recibo.
8. Tapar los datos sensibles de R56, P84 y R53.

### Importantes

9. Resto de las ejecuciones de Citas (cruce del paciente, reprogramar, cancelar, filtros, fecha pasada).
10. Resto del Panel (Marcar atendida, Avisar por WhatsApp, Reprogramar).
11. Pacientes: validaciones (DNI, repetido, menor de edad, pieza 19, detalle de anamnesis) y dar de baja.
12. Mantenimiento: guardar, repetido, desactivar y crear usuario.
13. Código que falta: `USP_PanelIndicadores`, `clsPanel_D`, `clsAtencion_D`, `clsPlanDetalle`, `clsAtencion`, `ConfigurarMenuPorRol`, `FuncionWebhook.cs`, SQL de pagos.
14. Diagrama de la BD por partes, legible.
15. Asistente: "¿qué citas hay hoy?", modo palabras clave y la variable `ANTHROPIC_API_KEY`.

### Opcionales

16. Odontograma, Consentimiento e Imágenes en ejecución (aclarando que todavía no guardan).
17. Compilación correcta.
18. SSMS: `Atencion` y `ConsultaAsistente` con datos.
19. Diseño de las demás pestañas de Pacientes en el Designer (para las tablas de componentes basta el `Designer.cs`).
20. Volver a tomar IA44, IA51, IA54, IA58 e IA124 partidas para que se lean.
