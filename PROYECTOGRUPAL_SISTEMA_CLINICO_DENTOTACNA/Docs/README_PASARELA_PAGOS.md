# Pasarela de pagos — Cobro con QR (Mercado Pago)

Guía para **configurar, usar y probar** el cobro con QR del módulo de Pagos de DentoTacna.

> **En una frase:** la recepcionista presiona **"Cobrar con QR"**, el paciente escanea con su celular y paga con **Yape o tarjeta**, y el sistema **registra el pago solo** en la base de datos cuando Mercado Pago lo aprueba.

---

## Índice
1. [Cómo funciona](#1-cómo-funciona)
2. [Requisitos](#2-requisitos)
3. [Configuración (una sola vez)](#3-configuración-una-sola-vez)
4. [Cómo cobrar con QR](#4-cómo-cobrar-con-qr)
5. [Probar sin dinero real (modo prueba)](#5-probar-sin-dinero-real-modo-prueba)
6. [Cobrar con dinero real (modo producción)](#6-cobrar-con-dinero-real-modo-producción)
7. [Problemas frecuentes](#7-problemas-frecuentes)
8. [Dónde está en el código](#8-dónde-está-en-el-código)
9. [Seguridad](#9-seguridad)
10. [Limitaciones y mejoras](#10-limitaciones-y-mejoras)

---

## 1. Cómo funciona

```
 frmPagos  ──"Cobrar con QR"──►  Mercado Pago crea un LINK de pago
                                        │
 frmCobroQR muestra el link como QR ◄───┘
        │
        │  cada 3 segundos: "¿ya pagaron?"
        ▼
 Mercado Pago responde ── "approved" ──► se guarda en Pago + PagoDetalle
                                          y la ventana se pone verde ✔
```

- La app es de **escritorio**, así que no puede recibir avisos de internet (*webhooks*). Por eso **pregunta cada 3 segundos** a Mercado Pago (*polling*), usando un código propio llamado **referencia** (`DT-<IdPaciente>-<fecha y hora>`).
- **Nada se guarda en la base de datos hasta que el pago está aprobado.** Antes de guardar se comprueba que se pagó **en soles** y **el monto pedido**.
- La referencia es **única** en la tabla `Pago`: aunque se verifique dos veces, el pago **no se duplica**.

---

## 2. Requisitos

| Qué | Para qué |
|---|---|
| Cuenta de **Mercado Pago Perú** (cuenta personal con DNI) | Recibir los cobros |
| Aplicación creada en **Mercado Pago Developers** (producto **Checkout Pro**) | Obtener el *Access Token* |
| Base de datos `DentoTacnaDB` con `BaseDatos/Pagos_Pasarela.sql` ejecutado | Tablas y procedimientos de pago |
| Paquete NuGet **QRCoder 1.4.3** | Dibujar el QR (Visual Studio lo descarga solo al compilar) |
| Internet en la PC | Hablar con Mercado Pago |

---

## 3. Configuración (una sola vez)

### 3.1 Base de datos
En SSMS, con la base **DentoTacnaDB** seleccionada, ejecutar (F5):
1. `BaseDatos/Pagos_Pasarela.sql` → agrega la columna `ReferenciaPasarela`, el método de pago **Mercado Pago** y los procedimientos.
2. *(Opcional)* `BaseDatos/DatosPrueba.sql` → pacientes, citas, planes y pagos de ejemplo.

> Si ya lo ejecutaste antes de que cambiaran los procedimientos, **vuelve a ejecutar `Pagos_Pasarela.sql`** (se puede ejecutar varias veces).

### 3.2 Crear la aplicación en Mercado Pago
1. Entrar a **mercadopago.com.pe/developers** con tu cuenta.
2. **Tus integraciones → Crear aplicación → Crear en el panel de integración**.
3. Solución: **Checkout Pro**. Tipo de API: **API de Preferences** (es la que usa el código).
4. Nombre: `DentoTacna`. Aceptar los términos y **Crear aplicación**.
5. **Credenciales de prueba → Activar credenciales** → copiar el **Access Token** (la *Public Key* no se usa).

### 3.3 Guardar el token en Windows
El token **no va en el código**: se guarda en una variable de entorno de Windows.

**Opción A — ventana de Windows**
1. Tecla Windows → escribir **"variables de entorno"** → **Editar las variables de entorno de esta cuenta**.
2. En *Variables de usuario* → **Nuevo…**
   - Nombre: `MERCADOPAGO_ACCESS_TOKEN`
   - Valor: *pegar el Access Token*
3. **Aceptar** y **Aceptar**.

**Opción B — CMD**
```
setx MERCADOPAGO_ACCESS_TOKEN "PEGAR_AQUI_EL_ACCESS_TOKEN"
```

**Comprobar** (en una ventana de CMD **nueva**):
```
echo %MERCADOPAGO_ACCESS_TOKEN%
```
Si muestra el token, está bien. Si muestra `%MERCADOPAGO_ACCESS_TOKEN%`, la variable no se guardó.

### 3.4 Reiniciar Visual Studio
**Cerrar todas las ventanas de Visual Studio** y abrirlo de nuevo. Los programas solo leen las variables de entorno **al abrirse**.

✅ Si todo está bien, en **Pagos** el botón **"Cobrar con QR"** se ve **verde** al marcar un cargo.

---

## 4. Cómo cobrar con QR

1. Menú **Pagos**.
2. En **Paciente**, escribir nombre, DNI o N.° de historia → **Buscar** (o Enter). Si hay varios, elegir de la lista.
3. En **Saldos del plan de tratamiento**, **marcar** los cargos a cobrar.
4. Elegir el tipo de pago:
   - **Pago total** → se cobra todo el saldo marcado.
   - **A cuenta (parcial)** → escribir el monto en **Monto recibido**.
5. Presionar **Cobrar con QR** (recuadro *Pasarela de pagos en línea*).
6. Se abre la ventana del QR con el monto y un contador de **15 minutos**.
7. El paciente **escanea el QR con la cámara de SU celular** y paga con **Yape** o **tarjeta**.
8. En segundos la ventana se pone **verde ✔ "¡Pago recibido!"** con el N.° de recibo y el N.° de operación de Mercado Pago.
9. **Listo** → el pago aparece en **Pagos de hoy** con método **Mercado Pago** y el saldo del cargo baja.

> Los campos **Método de pago**, **N.° de operación** y el botón **Cobrar / Registrar** son para el **cobro a mano** (efectivo, Yape con captura, etc.). Para el QR **no se usan**.

### Estados de la ventana del QR

| Color | Mensaje | Qué significa |
|---|---|---|
| 🔵 Azul | Esperando que el paciente escanee y pague… | Nadie pagó todavía |
| 🔵 Azul | El pago se está procesando… | Mercado Pago lo está revisando |
| 🔴 Rojo | El pago fue rechazado… | Se puede **reintentar con el mismo QR** |
| 🔴 Rojo | El QR venció | Pasaron 15 minutos: generar un QR nuevo |
| 🟢 Verde | ¡Pago recibido! | Guardado en la base de datos |

Si se cierra la ventana mientras espera, el sistema **pregunta una última vez** a Mercado Pago antes de cerrar, para no perder un pago que entró justo en ese momento.

---

## 5. Probar sin dinero real (modo prueba)

Con el **Access Token de prueba** no se mueve dinero.

1. En Developers → tu aplicación → **Cuentas de prueba** → crear una cuenta **Comprador** (país Perú). Anotar usuario y contraseña.
2. En DentoTacna, generar un QR (sección 4).
3. En la ventana del QR → **Copiar link**.
4. Abrir Chrome en **incógnito** (`Ctrl + Shift + N`) y pegar el link.
5. **Ingresar con la cuenta del comprador de prueba** (no con tu cuenta real).
6. Pagar con **Dinero disponible** (saldo ficticio) o con una **tarjeta de prueba** (menú *Tarjetas de prueba*, titular **APRO** = aprobado).
7. La ventana del QR se pone verde.

> En modo prueba **no funciona Yape real** ni tarjetas reales: Mercado Pago los rechaza.

---

## 6. Cobrar con dinero real (modo producción)

1. Developers → tu aplicación → **Credenciales de producción** → completar los datos y **activar**. Mercado Pago puede pedir **validar tu identidad** (DNI y selfie), solo dentro de su app o web oficial.
2. Cambiar la variable por el **Access Token de producción**:
   ```
   setx MERCADOPAGO_ACCESS_TOKEN "PEGAR_AQUI_EL_TOKEN_DE_PRODUCCION"
   ```
3. **Cerrar y abrir Visual Studio.**
4. Generar un **QR nuevo** (los QR creados con la clave de prueba siguen siendo de prueba).
5. **Otra persona** paga desde **su celular** con su Yape o tarjeta.
6. El dinero llega a tu cuenta de Mercado Pago (menos la comisión). Se ve en **Actividad**.

**Cómo saber que estás en producción:** al abrir el link, la página **no** muestra "Dinero disponible S/ 10,000" ni tarjetas de prueba.

**Después de la demo:**
- Devolver el pago desde **Actividad → el pago → Devolver** (opcional).
- **Volver a poner la clave de prueba** en la variable.

> ⚠️ **No puedes pagarte a ti misma.** Si abres el link con tu sesión de Mercado Pago iniciada (arriba dice tu nombre), Mercado Pago lo **rechaza** aunque escribas la tarjeta o el Yape de otra persona. Quien paga debe usar **su propio celular** o una ventana de **incógnito**.

---

## 7. Problemas frecuentes

| Problema | Causa | Solución |
|---|---|---|
| **"Cobrar con QR" está gris** | No hay cargos marcados o el sistema no encuentra el token | Marcar un cargo. Revisar la variable con `echo %MERCADOPAGO_ACCESS_TOKEN%` y **reiniciar Visual Studio** |
| Dice *"configure la variable de Windows MERCADOPAGO_ACCESS_TOKEN"* | La variable no existe o Visual Studio se abrió antes de crearla | Crear la variable (3.3) y reiniciar Visual Studio |
| *"Mercado Pago rechazó el Access Token"* | Token mal copiado, con espacios o renovado | Copiarlo de nuevo desde Developers |
| **Yape real rechazado** y no aparece nada en *Actividad* | Se está usando la **clave de prueba** o un **QR viejo** | Poner la clave de producción, reiniciar VS y generar un QR nuevo |
| **Rechaza con tarjeta y con Yape** | El link se abrió con **tu propia cuenta** de Mercado Pago | Pagar desde el celular de otra persona o en incógnito |
| *"Yape rechazó tu pago"* | Código de aprobación de Yape mal escrito o vencido, o límite diario | Generar un código nuevo en la app de Yape (menú → *Código de aprobación*) |
| Muchos rechazos seguidos | Protección antifraude de Mercado Pago | Esperar un rato antes de reintentar |
| La ventana se queda esperando | Se eligió **Banca y agentes** o **PagoEfectivo** (quedan pendientes) | Pagar con tarjeta o Yape |
| *"Sin respuesta de Mercado Pago, reintentando…"* | Sin internet o Mercado Pago lento | Sigue intentando solo; revisar la conexión |
| Error de base de datos al abrir Pagos | No se ejecutó `Pagos_Pasarela.sql` | Ejecutarlo en SSMS |
| *"El pago se aprobó en Mercado Pago pero no se pudo guardar"* | Falló la base de datos justo al registrar | Buscar el pago en *Actividad* y registrarlo a mano con su N.° de operación |

---

## 8. Dónde está en el código

| Capa | Archivo | Qué hace |
|---|---|---|
| Base de datos | `BaseDatos/Pagos_Pasarela.sql` | `ReferenciaPasarela` (única), método **Mercado Pago** (Id 6) y procedimientos `USP_ListarMetodosPago`, `USP_CargosPendientes`, `USP_PagosDelDia`, `USP_RegistrarPago`, `USP_RegistrarPagoDetalle` |
| Entidad | `CapaEntidad/clsCobroQR.cs` | `clsCobroQR` (cobro pedido) y `clsEstadoCobro` (respuesta de Mercado Pago) |
| Entidad | `CapaEntidad/clsPago.cs` | `clsPago`, `clsPagoDetalle`, `clsCargoPendiente`, `clsMetodoPago` |
| Datos | `CapaDatos/clsPago_D.cs` | Guarda el pago en **una transacción**: cabecera + una fila de detalle por cargo |
| Negocio | `CapaNegocio/clsMercadoPago.cs` | Habla con la API de Mercado Pago: crear el link y consultar el pago |
| Negocio | `CapaNegocio/clsPago_N.cs` | Reglas: validaciones, reparto del monto, `mtdIniciarCobroQR` y `mtdVerificarCobroQR` |
| Presentación | `frmPagos.cs` | Botón `btnCobrarQR` |
| Presentación | `frmCobroQR.cs` | Ventana del QR: `picQR`, `pnlEstado`, `timerConsulta` (3 s), `timerReloj` (1 s) |

### Dónde se usa el Access Token
Todo está en `CapaNegocio/clsMercadoPago.cs`:

```csharp
// Nombre de la variable de Windows
public const string VariableToken = "MERCADOPAGO_ACCESS_TOKEN";

// Leer el token de Windows
private static string Token
{
    get { return (Environment.GetEnvironmentVariable(VariableToken) ?? "").Trim(); }
}

// Enviarlo a Mercado Pago en cada petición
pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
```

### Llamadas a la API de Mercado Pago

| Paso | Petición | Para qué |
|---|---|---|
| Crear el cobro | `POST /checkout/preferences` | Envía monto, descripción y referencia; devuelve el **link** (`init_point`) |
| Verificar | `GET /v1/payments/search?external_reference=...` | Busca pagos con esa referencia y su estado (`approved`, `rejected`, …) |

---

## 9. Seguridad

- 🔒 El **Access Token es como una contraseña**: nunca en el código, en `App.config`, en GitHub ni en chats o grupos.
- 🔒 La **clave de producción no se comparte**, ni con el grupo. A los compañeros se les da la de **prueba** (por privado) o cada uno crea la suya.
- 🔒 Si un token se filtra, **renovarlo** desde Developers → tu aplicación → Credenciales.
- 🔒 Fotos de DNI o selfies **solo** dentro de la app o web oficial de Mercado Pago, nunca por WhatsApp, correo o links que lleguen.
- ⚠️ Es un **proyecto académico**: no emite boleta ni factura. No usarlo para cobrar a pacientes reales sin autorización de la clínica.

---

## 10. Limitaciones y mejoras

**Limitaciones**
- Si la PC se apaga justo después de que el paciente paga y antes de la siguiente verificación, el pago queda en Mercado Pago pero no en el sistema. Se encuentra en *Actividad* buscando la referencia `DT-<IdPaciente>-…` y se registra a mano.
- El QR vence a los **15 minutos** (`clsPago_N.MinutosQR`).
- Se usa la **API de Preferences** (flujo clásico de Checkout Pro). Mercado Pago recomienda la **API de Orders** para integraciones nuevas.

**Mejoras posibles**
- Enviar el link de pago por **WhatsApp** para cobrar saldos a distancia.
- **Webhook** en la nube para registrar pagos aunque la app esté cerrada.
- **Imprimir el recibo** y **anular pagos** (solo Administrador).
- Usar una **cuenta de negocio** (con RUC de la clínica) para que el dinero llegue a la empresa.
