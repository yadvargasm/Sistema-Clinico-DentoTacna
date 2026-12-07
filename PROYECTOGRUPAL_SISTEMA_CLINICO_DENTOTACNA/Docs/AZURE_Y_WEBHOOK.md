# DentoTacna en Azure + webhook de Mercado Pago

Guía para que los pagos con QR queden registrados **aunque la app esté cerrada**
(por ejemplo, un código CIP de PagoEfectivo que el paciente paga días después).

---

## 0. Si eres del grupo (la base y la función YA están creadas)

Yadhira ya creó todo en Azure. **No tienes que crear nada.** Solo:

1. Pásale a Yadhira tu IP pública (búscala en Google: "cuál es mi ip"). Ella la agrega en:
   portal → servidor SQL **dentotacna** → **Redes** → **Agregar una regla de firewall**.
2. Pídele **por privado** (nunca por GitHub ni por el grupo) la cadena de conexión y ejecuta en CMD:

   ```bat
   setx DENTOTACNA_CONEXION "Server=tcp:dentotacna.database.windows.net,1433;Initial Catalog=DentoTacnaDB;User ID=dentoadmin;Password=LA_CLAVE;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
   ```
3. Cierra y vuelve a abrir Visual Studio. La app ya trabaja con la base de Azure.
4. Para volver a tu base local: `REG delete HKCU\Environment /F /V DENTOTACNA_CONEXION` y reinicia VS.

El webhook ya está publicado y configurado en Mercado Pago: no hay que hacer nada para usarlo.

### Lo que se creó en Azure (para la exposición)

| Recurso | Nombre | Detalle |
|---|---|---|
| Grupo de recursos | `dentotacna` | Carpeta que agrupa todo |
| Servidor SQL | `dentotacna.database.windows.net` | Chile Central, usuario `dentoadmin` |
| Base de datos | `DentoTacnaDB` | Plan Básico (≈ 5 USD/mes del crédito de estudiante) |
| Aplicación de funciones | `dentotacna-webhook` | Consumo flexible, .NET 10 aislado, South Central US |

> *Azure for Students* solo permite algunas regiones: la base quedó en Chile Central y la función en South Central US (Brazil South fue rechazada).

---

## 1. La idea en una imagen

```
 ANTES (solo polling)                       AHORA (polling + webhook)

 App abierta ──cada 3 s──► Mercado Pago      App abierta ──cada 3 s──► Mercado Pago
     │                                           │  (igual que antes)
     ▼                                           ▼
 Base local (LocalDB)                        Azure SQL  ◄──── Azure Function ◄── Mercado Pago avisa
                                                               (webhook)         "se pagó el 123"
 Si la app se cierra, nadie                  Si la app está cerrada, el webhook
 se entera del pago.                         registra el pago igual.
```

Para que funcione hacen falta **dos cosas en internet**:

| Pieza | Para qué | Por qué en la nube |
|---|---|---|
| **Azure SQL** | La base de datos DentoTacnaDB | La Azure Function no puede entrar a la LocalDB de una laptop. |
| **Azure Function** | Recibe el aviso de Mercado Pago y guarda el pago | Mercado Pago necesita una dirección pública (https) que esté siempre encendida. |

---

## 2. Qué se agregó al código (y qué hace cada parte)

### 2.1 Base de datos — parte final de `DentoTacnaDB.sql` / `DentoTacnaDB_Azure.sql`

| Objeto | Qué hace |
|---|---|
| Tabla `CobroPendiente` | Una fila por cada QR creado: referencia (`DT-…`), paciente, monto, tipo (T/C), estado (`Pendiente` / `Pagado` / `Revisar`). |
| Tabla `CobroPendienteDetalle` | A qué cargos del plan se aplicará ese cobro (como `PagoDetalle`, pero antes de pagar). |
| `USP_RegistrarCobroPendiente` y `…Detalle` | Los llama la app al crear el QR. |
| `USP_RegistrarPagoWebhook` | Lo llama la Azure Function. Revisa si ya estaba registrado (no duplica), comprueba moneda, monto y saldo, y copia el cobro a `Pago` + `PagoDetalle`. |
| `USP_CobrosPorRevisar` | Lista los cobros que Mercado Pago cobró pero que no cuadraron (para que la clínica los revise). |

**¿Por qué no se duplica?** La app y el webhook pueden enterarse del mismo pago.
Los dos usan la misma columna `Pago.ReferenciaPasarela` (que es única) y el mismo
candado por paciente (`sp_getapplock`). El que llega segundo ve que ya existe y no inserta nada.

### 2.2 App de escritorio (3 cambios pequeños)

1. **`CapaDatos/clsPago_D.cs` → `mtdRegistrarCobroPendiente`**: guarda la cabecera y los cargos del cobro en una transacción (igual que `mtdRegistrarPago`).
2. **`CapaNegocio/clsPago_N.cs` → `mtdIniciarCobroQR`**: después de crear el link en Mercado Pago, llama al método anterior. Es **una sola línea nueva**.
3. **`CapaDatos/clsConexion.cs`**: si existe la variable de Windows `DENTOTACNA_CONEXION`, usa esa cadena; si no, usa la de `App.config` (LocalDB). Así la contraseña de Azure **nunca** se escribe en el código ni se sube a GitHub. Es lo mismo que ya hacemos con el token de Mercado Pago.

### 2.3 Azure Function — carpeta `WebhookMercadoPago/`

| Archivo | Qué es |
|---|---|
| `WebhookMercadoPago.csproj` | Proyecto .NET 10 (modelo *isolated worker*). |
| `Program.cs` | Arranque. No se toca. |
| `host.json` | Configuración básica de Azure Functions. |
| `local.settings.ejemplo.json` | Plantilla de variables para probar en tu PC. Se copia como `local.settings.json` (ese archivo **no** se sube: está en `.gitignore`). |
| `FuncionWebhook.cs` | La lógica, en 4 pasos (explicados abajo). |

**Los 4 pasos de `FuncionWebhook.cs`:**

1. **Leer el aviso.** Mercado Pago manda algo como `?type=payment&data.id=123`. Si no es un pago, responde 200 y no hace nada.
2. **Comprobar la firma.** Mercado Pago firma cada aviso con una clave secreta (`x-signature`). La función arma el texto `id:123;request-id:…;ts:…;`, calcula su HMAC‑SHA256 con la clave y lo compara. Si no coincide, responde 401: alguien intentó falsificar un aviso.
3. **Preguntar a Mercado Pago.** No se cree el aviso: llama a `GET /v1/payments/123` con el Access Token y lee estado, monto, moneda y `external_reference` (`DT-…`).
4. **Guardar.** Si está `approved` y la referencia empieza con `DT-`, llama a `USP_RegistrarPagoWebhook`.

**¿Qué responde y por qué importa?**

| Respuesta | Cuándo | Qué hace Mercado Pago |
|---|---|---|
| 200 | Todo bien, o el aviso no aplica (pendiente, rechazado, otro tipo) | Deja de avisar. |
| 401 | Firma falsa | — |
| 500 | Error temporal (sin conexión, base pausada) | **Reintenta más tarde.** Así no se pierde el pago. |

Un CIP que todavía no se paga llega como `pending` → se responde 200 y no se guarda nada.
Cuando el paciente lo paga, Mercado Pago **vuelve a avisar** con `approved` y ahí se registra.

---

## 3. Paso a paso

> Usa **credenciales de prueba** (`TEST-…`) hasta que todo funcione. Al final cambias a producción.

### Paso 1 — Crear la base en Azure SQL (gratis)

1. Entra a <https://portal.azure.com> → busca **"Azure SQL"** → **Crear** → **Base de datos SQL**.
2. Si aparece el cartel **"¿Quiere probar Azure SQL Database gratis?"**, pulsa **Aplicar oferta**. Esto da 100 000 segundos de vCore y 32 GB al mes, sin costo.
3. Llena:
   - **Grupo de recursos:** crear nuevo → `rg-dentotacna`.
   - **Nombre de la base:** `DentoTacnaDB`.
   - **Servidor:** crear nuevo → nombre único (ej. `dentotacna-sql-tunombre`), región cercana (ej. *Brazil South* o *East US 2*).
   - **Autenticación:** *Usar autenticación de SQL* → usuario (ej. `dentoadmin`) y una contraseña fuerte. **Guárdala en un lugar seguro, no en el código.**
   - **Comportamiento cuando se alcance el límite gratis:** *Pausar automáticamente la base hasta el próximo mes* (así nunca te cobran).
4. Pestaña **Redes**:
   - Método de conectividad: **Punto de conexión público**.
   - **Permitir que los servicios y recursos de Azure accedan a este servidor: Sí** (lo necesita la Azure Function).
   - **Agregar la dirección IP del cliente actual: Sí** (tu PC).
5. **Revisar y crear** → **Crear**. Tarda unos minutos.

> Cada compañero que use la app desde su PC debe agregar su IP en: servidor SQL → **Redes** → **Agregar la IP del cliente**.

### Paso 2 — Crear las tablas en Azure

1. En Visual Studio: **Ver → Explorador de objetos de SQL Server** → **Agregar SQL Server** → servidor `<servidor>.database.windows.net`, autenticación SQL, base `DentoTacnaDB`, Cifrar: Mandatory.
2. Abrir `BaseDatos/DentoTacnaDB_Azure.sql`, conectarse a **DentoTacnaDB** (no a `master`) y **Ejecutar una sola vez** sobre la base vacía. Trae todo: tablas, procedimientos, pasarela, webhook, datos de prueba y la hora de Perú.

> En la carpeta `BaseDatos` solo hay **dos** scripts, con el mismo contenido:
> - `DentoTacnaDB.sql` → para **LocalDB / SQL Server local**: borra la base si existe y la crea de nuevo.
> - `DentoTacnaDB_Azure.sql` → para **Azure SQL**: igual, pero sin borrar ni crear la base (Azure no lo permite).
>
> Las fechas usan `SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'` (hora de Perú) en vez de `SYSDATETIME()`, porque Azure trabaja en hora UTC.

### Paso 3 — Conectar la app de escritorio a Azure

1. En el portal: tu base → **Cadenas de conexión** → pestaña **ADO.NET** → copia la cadena y reemplaza `{your_password}` por tu contraseña.
2. En **CMD** (una sola vez por PC):

   ```bat
   setx DENTOTACNA_CONEXION "Server=tcp:dentotacna-sql-tunombre.database.windows.net,1433;Initial Catalog=DentoTacnaDB;User ID=dentoadmin;Password=TU_CLAVE;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
   ```

3. **Cierra y vuelve a abrir Visual Studio** (igual que con el token).
4. Ejecuta la app: ya trabaja con Azure. Para volver a LocalDB: `REG delete HKCU\Environment /F /V DENTOTACNA_CONEXION` y reinicia VS.

> La primera conexión del día puede tardar hasta un minuto: la base gratuita se "duerme" cuando no se usa y despierta sola.

### Paso 4 — Instalar las herramientas para la Azure Function

Visual Studio 2022 no compila .NET 10. Instala (una vez):

1. **SDK de .NET 10**: <https://dotnet.microsoft.com/download/dotnet/10.0> → *SDK x64*.
2. **Azure Functions Core Tools v4** (instalador MSI): <https://learn.microsoft.com/azure/azure-functions/functions-run-local>.
3. **Azure CLI**: <https://aka.ms/installazurecliwindows>.

Comprueba en una CMD nueva:

```bat
dotnet --version
func --version
az --version
```

(Con **Visual Studio 2026** también puedes abrir el proyecto y publicarlo con clic derecho → Publicar.)

### Paso 5 — Crear la Function App

1. Portal → **Crear un recurso** → **Function App**.
2. Plan de hospedaje: **Consumo flexible** (*Flex Consumption*).
3. Llena:
   - **Grupo de recursos:** `rg-dentotacna`.
   - **Nombre:** único, ej. `dentotacna-webhook-tunombre`.
   - **Pila en tiempo de ejecución:** **.NET** → versión **10 (aislado)**.
   - **Región:** una permitida por tu suscripción. Con *Azure for Students* funcionó **South Central US**; si sale `RequestDisallowedByAzure`, prueba otra.
4. **Revisar y crear** → **Crear**.
5. Ya creada: **Configuración → Variables de entorno** → agrega estas tres (botón **+ Agregar**) y luego **Aplicar**:

   | Nombre | Valor |
   |---|---|
   | `MERCADOPAGO_ACCESS_TOKEN` | El mismo token que tienes en tu PC (de prueba por ahora). |
   | `DENTOTACNA_CONEXION` | La cadena de Azure SQL del paso 3. |
   | `MERCADOPAGO_WEBHOOK_SECRET` | Lo pondrás en el paso 7. Déjalo para después. |

> Estos valores quedan guardados **solo en Azure**, cifrados. No van al código.

### Paso 6 — Publicar la función

En CMD, dentro de la carpeta `WebhookMercadoPago`:

```bat
az login
func azure functionapp publish dentotacna-webhook --dotnet-isolated
```

Al terminar muestra la dirección, algo así:

```
Functions in dentotacna-webhook-tunombre:
    WebhookMercadoPago - [httpTrigger]
        Invoke url: https://dentotacna-webhook-tunombre….azurewebsites.net/api/webhookmercadopago
```

Copia esa **Invoke url**. (También está en el portal: Function App → la función → **Obtener dirección URL de la función**.)

### Paso 7 — Configurar el webhook en Mercado Pago

1. <https://www.mercadopago.com.pe/developers/panel/app> → tu aplicación → **Webhooks** → **Configurar notificaciones**.
2. **URL modo de prueba:** pega la Invoke url. (Cuando pases a producción, pega la misma en **URL modo productivo**.)
3. **Eventos:** marca solo **Pagos**.
4. **Guardar**. Aparece una **clave secreta**: cópiala y pégala en Azure como `MERCADOPAGO_WEBHOOK_SECRET` (paso 5.5) → **Aplicar**.
5. Botón **Simular**: envía un aviso de prueba. La función debe responder **200** ("El pago … no existe en esta cuenta" es normal: es un Id de mentira).

### Paso 8 — La prueba de verdad: pagar con la app cerrada

1. Abre DentoTacna → Pagos → elige paciente → **Cobrar con QR**.
2. **Cierra** la ventana del QR y **cierra la app**.
3. Abre el link en una ventana de incógnito, entra con el **comprador de prueba** y paga (tarjeta con titular `APRO`).
4. Espera unos segundos. En Azure: Function App → la función → **Registros** (o *Monitor*): debe decir `Registrado: Pago registrado con recibo R-0000xx`.
5. Abre la app → Pagos → **Pagos de hoy**: el pago aparece, con método **Mercado Pago** y el número de operación.

Si algo no cuadró, ejecuta en la base:

```sql
EXEC dbo.USP_CobrosPorRevisar;
```

---

## 4. Seguridad (repasar antes de subir a GitHub)

- El repositorio es **público**. Nunca subas: el Access Token, la clave secreta del webhook, ni una cadena de conexión con usuario y contraseña reales.
- `local.settings.json` está en `.gitignore`. Solo se sube `local.settings.ejemplo.json` (con textos de ejemplo).
- `App.config` sigue apuntando a LocalDB. Azure se usa por la variable `DENTOTACNA_CONEXION`.
- Si alguna clave se filtró: en Mercado Pago **renueva** las credenciales; en Azure SQL cambia la contraseña (servidor → **Restablecer contraseña**).

## 5. Problemas comunes

| Síntoma | Causa probable | Solución |
|---|---|---|
| La app dice "Cannot open server … client IP not allowed" | Tu IP no está en el firewall | Servidor SQL → Redes → Agregar IP del cliente. |
| La app tarda ~1 min al abrir | La base gratuita estaba dormida | Normal. La siguiente vez es rápida. |
| La función responde 401 | Clave secreta mal copiada | Vuelve a copiarla en `MERCADOPAGO_WEBHOOK_SECRET`. |
| La función responde 500 | Falta una variable, o la base estaba dormida | Mira **Registros**. Mercado Pago reintentará solo. |
| Pagó pero quedó en `Revisar` | El monto no coincide o el cargo ya se cobró por otro medio | `EXEC dbo.USP_CobrosPorRevisar;` y resolver a mano. |
| El webhook no llega nunca | URL mal pegada o evento "Pagos" sin marcar | Revisa el paso 7 y usa **Simular**. |
