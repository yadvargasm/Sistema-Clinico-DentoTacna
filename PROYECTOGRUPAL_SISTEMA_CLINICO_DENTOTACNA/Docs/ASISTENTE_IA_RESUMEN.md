# Asistente IA — Resumen de la versión final

**Responsable:** Gustavo
**Formulario:** `frmAsistente`

Resumen simple de cómo quedó el asistente. El detalle de cada paso está en `ASISTENTE_IA.md`.

---

### ¿Qué es?
Un chat dentro del sistema (`frmAsistente`) donde el personal de la clínica pregunta con sus propias palabras
("¿qué citas tengo mañana?", "¿cuánto debe María Castillo?") y el asistente responde con un texto y, si hace falta,
una tabla con datos reales de la base de datos.

### ¿Cómo funciona?
1. **Con IA (modo principal):** usa **Claude Haiku 5.5** de Anthropic. La IA no escribe SQL ni toca la base:
   solo puede elegir entre **12 herramientas de solo lectura** escritas en C#, que llaman a procedimientos `USP_IA_*`.
2. **Sin IA (respaldo):** si la PC no tiene API key, no hay internet o la IA falla, responde por **palabras clave**
   ("citas", "saldo", "cobrado", "alergias"…) leyendo la misma base. El asistente nunca se queda sin responder.

### ¿Qué puede consultar?
| Tema | Herramientas |
|---|---|
| Citas | Citas de un día (con teléfono y recordatorio) · citas de un rango de fechas, también por odontólogo |
| Pacientes | Buscar paciente · alertas de la anamnesis · última visita · historial de atenciones |
| Dinero | Saldo de un paciente · pacientes que deben · cobrado de un día · cobrado de un período |
| Tratamientos | Plan de tratamiento completo del paciente |
| Reportes | Estadísticas de un período: citas por estado y por odontólogo, tratamientos más agendados, cobros y pacientes nuevos |

Además recuerda la conversación (entiende "¿y sus alergias?") y entiende fechas como "el viernes" o "este mes".

### ¿Qué NO puede hacer? (a propósito)
- No crea, mueve ni cancela citas, no registra pagos y no cambia fichas: **no tiene ninguna herramienta que escriba**.
- No envía a la IA el DNI, la dirección, el responsable ni las imágenes del paciente (mínimo de datos a un servicio externo).
- Límites: citas de hasta 31 días y reportes de hasta 366 días por consulta.

### ¿Qué se hizo, en orden?
1. **Base de datos:** 13 procedimientos `USP_IA_*` (12 de lectura + 1 que guarda el historial del chat) en
   `BaseDatos/DentoTacnaDB.sql`, sección 11 "Asistente IA".
2. **Capas del sistema:** `clsRespuestaAsistente` (entidad), `clsAsistente_D` (datos) y `clsAsistente_N` (negocio,
   con las palabras clave, la búsqueda de pacientes y la validación de fechas).
3. **Conexión con la IA:** paquete NuGet `Anthropic`, interfaz `IProveedorIA` y clase `ProveedorClaude`
   con las 12 herramientas.
4. **Formulario:** `frmAsistente` dejó de usar datos de prueba (`DatosDemo`), responde sin congelarse
   ("Escribiendo…") y muestra en el panel Estado si está conectado y en qué modo. El diseño no se cambió.
5. **Pruebas:** compilación, pruebas de consola con datos de prueba, prueba sin base de datos, API key falsa,
   servidor simulado para el ciclo de herramientas y preguntas reales a Claude dentro de la app.

### ¿Cómo se activa la IA en una PC?
1. Crear una API key en console.anthropic.com (opción "En otro lugar").
2. Guardarla una vez: `setx ANTHROPIC_API_KEY "sk-ant-..."`.
3. Reiniciar Visual Studio. El subtítulo del asistente dirá "· Claude Haiku 5.5".

Sin la API key el asistente funciona igual, pero con palabras clave. La key nunca va en el código ni en GitHub.

### Pendiente
- Probar en la app las preguntas de las 5 herramientas nuevas (Fase 2.1).
- Guardar el historial por usuario cuando el login valide contra `dbo.Usuario`.
- Odontograma y consentimientos como herramientas, cuando el módulo de Pacientes guarde en la base.
- Fase 3 (opcional): resumen del día en el panel y mensaje de WhatsApp para "Avisar".

