# Asistente IA — Cómo activarlo en tu PC

**Para:** cualquier integrante del equipo que quiera usar el Asistente IA (`frmAsistente`) con Claude.
**Responsable del módulo:** Gustavo

Sin estos pasos el asistente **igual funciona**, pero en modo **palabras clave** ("citas hoy", "saldo Castillo"…).
Con la API key responde a preguntas en lenguaje natural usando **Claude Haiku 5.5**.

---

## 1. Requisitos

- Haber clonado el repositorio y que la solución **compile** (Visual Studio restaura solo el paquete NuGet `Anthropic`).
  Si falla, clic derecho en la solución → *Restaurar paquetes NuGet*.
- Tener la base de datos creada con `BaseDatos/DentoTacnaDB.sql` (local) o usar la de Azure
  (`DENTOTACNA_CONEXION`, ver `AZURE_Y_WEBHOOK.md`). Las dos ya traen los 13 procedimientos `USP_IA_*`.
- Conexión a internet.
- Una **API key de Anthropic** (paso 2).

## 2. Conseguir la API key

Hay dos formas. Elige una:

### Opción A — Gustavo te da una key (recomendada para el equipo)
1. Pídele a Gustavo una key. Él la crea en su cuenta de console.anthropic.com, **una key por persona**
   (con tu nombre), así se puede revocar sola si hace falta.
2. Te la pasa **por mensaje privado**, nunca por el grupo, GitHub, el informe ni el chat del asistente.
3. El consumo se cobra al crédito de Gustavo. Es muy barato (Haiku 5.5: US$ 0.10 / 0.50 por millón de tokens),
   pero úsala solo para el proyecto.

### Opción B — Crear tu propia key
1. Entra a **console.anthropic.com** y crea una cuenta.
2. En *Billing*, carga crédito (con US$ 5 sobra para todo el curso).
3. En *API Keys* → *Create key*. Si pregunta dónde la vas a usar, elige **"En otro lugar"** (clave de API).
   Las otras opciones ("Tu propia computadora", nube, CI) inician sesión con la CLI y no sirven para la app.
4. Copia la key (empieza con `sk-ant-`). Solo se muestra una vez.

## 3. Guardar la key en Windows (una sola vez por PC)

Abre **PowerShell** o **CMD** y ejecuta (con tu key):

```powershell
setx ANTHROPIC_API_KEY "sk-ant-PEGA-AQUI-TU-KEY"
```

Debe decir `CORRECTO: se guardó el valor especificado.`

> La key **nunca** se escribe en el código, en `App.config` ni se sube a GitHub. La app la lee de esta variable.

## 4. Reiniciar Visual Studio

`setx` solo afecta a los programas que se abren **después**. Cierra Visual Studio por completo y vuelve a abrirlo
(si abres la `.exe` directamente, ciérrala y ábrela de nuevo).

## 5. Comprobar que funciona

1. Ejecuta la app, inicia sesión y abre el **Asistente IA**.
2. El subtítulo y el panel *Estado* deben decir **"Conectado · Claude Haiku 5.5"**.
   Si dice "Palabras clave", la app no ve la variable (vuelve al paso 4).
3. Prueba preguntas como:
   - ¿Qué citas tengo mañana?
   - ¿Cuánto debe María Castillo?
   - ¿Cuánto se cobró este mes?
   - ¿Qué tratamiento se agendó más en noviembre?

## 6. Problemas comunes

| Lo que ves | Causa | Qué hacer |
|---|---|---|
| Modo "Palabras clave" | La variable no existe o Visual Studio no se reinició | Repite el paso 3 y reinicia Visual Studio. Verifica con `echo %ANTHROPIC_API_KEY%` en una CMD **nueva** |
| "(Respondí con palabras clave: La API key de Anthropic no es válida.)" | Key mal copiada o revocada | Vuelve a copiarla completa o pide una nueva |
| "Se alcanzó el límite de uso de la IA" | Sin crédito o demasiadas preguntas seguidas | Espera un momento o carga crédito en *Billing* |
| "No hay conexión a internet" | Sin red o firewall | Revisa la conexión |
| "No pude conectarme a la base de datos…" | Problema de la BD, no de la IA | Revisa `App.config` o `DENTOTACNA_CONEXION` |

## 7. Quitar o cambiar la key

- **Cambiarla:** vuelve a ejecutar `setx ANTHROPIC_API_KEY "nueva-key"` y reinicia Visual Studio.
- **Quitarla de la PC:**
  ```powershell
  REG delete HKCU\Environment /F /V ANTHROPIC_API_KEY
  ```
- **Revocarla** (si se filtró): en console.anthropic.com → *API Keys* → *Disable/Delete*. Si era una key de Gustavo, avísale.

## 8. Qué datos se envían a la IA

- Solo los resultados de las consultas de **solo lectura** (`USP_IA_*`): citas, saldos, cobros, plan, historial y alertas.
- **No** se envían DNI, dirección, responsable ni imágenes del paciente.
- La IA **no puede** crear, cambiar ni borrar nada en la base.

Más detalle: `ASISTENTE_IA_RESUMEN.md` (resumen) y `ASISTENTE_IA.md` (bitácora completa).
