# Pagos y pasarela con QR (Mercado Pago)

**Responsable:** Yadhira
**Formularios:** `frmPagos`, `frmCobroQR` (nuevo)
**Fecha:** 05/12/2026

Este documento explica el módulo de Pagos conectado a la BD y el cobro con QR de Mercado Pago:
qué hace cada archivo, cómo ponerlo a funcionar y cómo explicarlo en la sustentación.

---

## 1. La idea en una frase

La recepcionista elige los cargos, presiona **"Cobrar con QR"**, el paciente escanea con su celular y paga
(Yape o tarjeta). La app **pregunta a Mercado Pago cada 3 segundos** si ya se pagó y, apenas el pago
sale *aprobado*, lo guarda sola en `Pago` y `PagoDetalle`.

¿Por qué preguntar cada 3 segundos (*polling*) y no esperar un aviso (*webhook*)? Porque un webhook necesita
una página con dirección pública en internet, y nuestra app es de escritorio. Preguntar cada pocos segundos
no necesita servidor.

```
 frmPagos ──"Cobrar con QR"──► clsPago_N.mtdIniciarCobroQR ──► clsMercadoPago.CrearLinkAsync ──► Mercado Pago
                                                                                         ◄── link de pago
 frmCobroQR muestra el link como QR (QRCoder)

 cada 3 s: frmCobroQR ──► clsPago_N.mtdVerificarCobroQR ──► clsMercadoPago.ConsultarAsync ──► Mercado Pago
                                     │                                                      ◄── "approved"
                                     └── si está aprobado y el monto coincide:
                                         clsPago_D.mtdRegistrarPago ──► USP_RegistrarPago ──► Pago + PagoDetalle
```

## 2. Archivos por capa

| Capa | Archivo | Qué hace |
|---|---|---|
| BD | `BaseDatos/Pagos_Pasarela.sql` | Columna `Pago.ReferenciaPasarela` (única), método 6 "Mercado Pago" y 4 procedimientos |
| Entidad | `CapaEntidad/clsPago.cs` | `clsPago`, `clsPagoDetalle`, `clsCargoPendiente`, `clsMetodoPago` |
| Entidad | `CapaEntidad/clsCobroQR.cs` | `clsCobroQR` (cobro pedido, aún no guardado) y `clsEstadoCobro` (respuesta de Mercado Pago) |
| Datos | `CapaDatos/clsPago_D.cs` | Solo ejecuta los procedimientos |
| Negocio | `CapaNegocio/clsPago_N.cs` | Validaciones, reparto del monto entre cargos, cobro a mano y los 2 pasos del QR |
| Negocio | `CapaNegocio/clsMercadoPago.cs` | Habla con la API de Mercado Pago (crear link y consultar pago). Igual que `ProveedorClaude` con Anthropic |
| Presentación | `frmPagos.cs` + `.Designer.cs` | Ya no usa `DatosDemo`. Controles nuevos en el diseñador: `btnBuscarPaciente`, `lstPacientes` y `btnCobrarQR` (antes `tagProximaVersion`) |
| Presentación | `frmCobroQR.cs` + `.Designer.cs` | Ventana del QR hecha en el diseñador: `picQR`, `lblMonto`, `pnlEstado`/`lblEstado`, `lblTiempo`, `btnCancelar`, `timerConsulta` (3 s) y `timerReloj` (1 s) |
| Presentación | `frmPrincipal.cs` | "Cobrar" del panel abre Pagos con el próximo paciente ya elegido |

### Procedimientos nuevos

| Procedimiento | Qué hace |
|---|---|
| `USP_ListarMetodosPago` | Métodos activos para el combo |
| `USP_CargosPendientes` | Filas del plan del paciente con saldo > 0 (de `vw_PlanSaldo`) |
| `USP_PagosDelDia` | Pagos de una fecha (de `vw_Pagos`) |
| `USP_RegistrarPago` | Inserta `Pago` + `PagoDetalle` en **una transacción**. El detalle llega como JSON y se lee con `OPENJSON` |

`USP_RegistrarPago` vuelve a revisar todo aunque Negocio ya lo hizo, porque dos personas podrían cobrar lo mismo
a la vez: usa un candado por paciente (`sp_getapplock`), comprueba que cada cargo sea del paciente y tenga saldo,
y si la `ReferenciaPasarela` ya existe **no duplica** el pago (devuelve el que ya estaba).

### Reglas de negocio (`clsPago_N`)

- Paciente, al menos un cargo, método y monto obligatorios; monto con 2 decimales como máximo.
- Solo el efectivo da vuelto. Con tarjeta, Yape, Plin o transferencia el monto debe ser exacto.
- Si no es efectivo, el N.° de operación es obligatorio (4 a 30 letras o números).
- "Pago total" exige cubrir todo el saldo marcado; "A cuenta" debe ser menor.
- El monto se reparte en el orden de la tabla: primero se completa el primer cargo, luego el segundo...
- Con QR: el monto no puede pasar el saldo elegido. Al aprobarse se comprueba que se pagó **en soles** y
  **al menos el monto pedido**; si no, no se registra y se avisa.

---

## 3. Cómo ponerlo a funcionar

### Paso 1. Base de datos
Abrir `BaseDatos/Pagos_Pasarela.sql` en SSMS, elegir `DentoTacnaDB` y F5. No hace falta recrear la base
y se puede ejecutar varias veces.

### Paso 2. Librería del QR
El paquete **QRCoder 1.4.3** ya está en `packages.config`: Visual Studio lo descarga solo al compilar
(*Compilar → Recompilar solución*). Si marca que falta, clic derecho en la solución → *Restaurar paquetes NuGet*.

### Paso 3. Credenciales de Mercado Pago
1. Crear (o usar) una cuenta en mercadopago.com.pe.
2. Entrar a **Mercado Pago Developers → Tus integraciones → Crear aplicación**. Elegir pagos en línea / **Checkout Pro**.
3. En la aplicación, copiar el **Access Token de prueba** (credenciales de prueba).
4. Guardarlo en la PC como variable de entorno (una sola vez), en una consola:
   ```
   setx MERCADOPAGO_ACCESS_TOKEN "APP_USR-xxxxxxxx..."
   ```
5. Cerrar y volver a abrir Visual Studio para que tome la variable.

> ⚠️ El Access Token es como una contraseña de la cuenta: **nunca** en el código, en `App.config` ni en GitHub.

Sin la variable, el módulo funciona igual con el cobro a mano y el botón "Cobrar con QR" queda desactivado.

### Paso 4. Probar sin dinero real
- En *Tus integraciones* crear las **cuentas de prueba** (una vendedora y una compradora) y usar las
  **tarjetas de prueba** que da Mercado Pago (en su documentación, el nombre del titular decide el resultado,
  por ejemplo `APRO` = aprobado).
- En la ventana del QR está el enlace **"Abrir el link en este equipo"**: ábrelo, inicia sesión con la cuenta
  compradora de prueba y paga con la tarjeta de prueba. En menos de 3 segundos la ventana debe ponerse verde.

### Paso 5. Demo con dinero real (opcional)
1. En la aplicación de Mercado Pago, activar las **credenciales de producción** (puede pedir completar datos).
2. Cambiar la variable: `setx MERCADOPAGO_ACCESS_TOKEN "<access token de producción>"` y reiniciar Visual Studio.
3. Crear en el sistema un cargo pequeño (por ejemplo S/ 1.00) y cobrarlo con QR desde un celular real (Yape o tarjeta).
4. Después de la demo se puede **devolver** el pago desde el panel de Mercado Pago.

Mercado Pago cobra comisión por cada pago (unos céntimos en S/ 1.00).

---

## 4. Pruebas sugeridas

| # | Prueba | Resultado esperado |
|---|---|---|
| 1 | Buscar paciente por apellido, DNI y HC | Se cargan sus saldos |
| 2 | Efectivo, pago total, entrega más dinero | Muestra vuelto, se guarda, el saldo baja |
| 3 | Yape sin N.° de operación | Pide el N.° de operación |
| 4 | Yape con monto distinto al total | "Solo el efectivo da vuelto" |
| 5 | A cuenta de S/ 50 en dos cargos | Se aplica al primero; queda saldo |
| 6 | QR sin variable de entorno | Botón desactivado y mensaje de cómo activarlo |
| 7 | QR con pago de prueba aprobado | Ventana verde, recibo nuevo en "Pagos de hoy" con método Mercado Pago |
| 8 | QR con tarjeta rechazada | Mensaje en rojo, se puede reintentar con el mismo QR |
| 9 | Cerrar la ventana del QR justo después de pagar | Antes de cerrar consulta una última vez y registra el pago |
| 10 | Desconectar internet con el QR abierto | "Reintentando…", no se cae; al volver internet sigue |
| 11 | Preguntar al Asistente IA "¿cuánto se cobró hoy?" | Aparece también lo cobrado con Mercado Pago |

---

## 5. Cómo explicarlo en la sustentación (guion corto)

1. "La app es de escritorio, así que no puede recibir avisos de internet. Por eso **pregunta cada 3 segundos** a
   Mercado Pago por el pago, usando un código propio (`external_reference`) que le mandamos al crear el cobro."
2. "El QR es el **link de pago** que nos devuelve Mercado Pago, convertido en imagen con la librería QRCoder."
3. "Nada se guarda en la BD hasta que Mercado Pago dice **approved**; antes verificamos moneda y monto."
4. "El registro es **una transacción**: si falla el detalle, no queda un pago a medias."
5. "La referencia es **única** en la tabla: aunque la app verifique dos veces, el pago no se duplica."
6. "El token va en una **variable de entorno**, igual que la API key del Asistente IA."

---

## 6. Limitaciones conocidas

- Si la PC se apaga justo después de que el paciente paga y antes de la siguiente verificación, el pago queda en
  Mercado Pago pero no en el sistema. Se encuentra en el panel de Mercado Pago buscando la referencia
  `DT-<IdPaciente>-<fecha y hora>` y se registra a mano con el método "Transferencia"/N.° de operación.
  (La mejora sería un webhook en la nube, ver abajo.)
- El QR vence a los 15 minutos (`clsPago_N.MinutosQR`).
- No hay anulación de pagos todavía (la tabla ya tiene la columna `Anulado`).
- Este código se escribió sin poder compilarlo: al abrirlo en Visual Studio, compilar (Ctrl+Shift+B) y corregir lo que marque.

## 7. Mejoras posibles

- Enviar el mismo link por WhatsApp para cobrar saldos a distancia (ya existe el envío de recordatorios).
- Webhook en Azure Functions para registrar el pago aunque la app esté cerrada.
- Imprimir el recibo (como el consentimiento, con `Tema.VistaImpresion`).
- Anular pagos (solo Administrador).
