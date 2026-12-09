# Bitácora de Gustavo — integración, base de datos y pruebas

**Responsable:** Gustavo
**Rama:** `Trabaja-aqui-Yadhi`

Este archivo registra, en orden, todo lo que Gustavo hace en el proyecto y que no pertenece
a un módulo con bitácora propia:

- Pacientes, Citas, Atenciones y Panel → `PACIENTES_CITAS_ATENCIONES.md`
- Asistente IA → `ASISTENTE_IA.md`
- Pagos y Mercado Pago (cómo funciona) → `PAGOS_PASARELA.md`

Para cada día se anota qué se hizo, qué se decidió, qué archivos se tocaron, cómo se probó y qué queda pendiente.

---

## 06/12/2026 — Integración de Mercado Pago y RENIEC, base única y pruebas

### 1. Revisión de ramas en GitHub
- **Rama nueva:** `API-RENIEC` (Yadhira): consulta de DNI con la API de RENIEC. Ya se fusionó en `Trabaja-aqui-Yadhi` (PR #4).
- `Trabaja-aqui-Yadhi` recibió 7 commits:
  - módulo de Pagos con procedimientos almacenados;
  - cobro con QR de Mercado Pago (`clsMercadoPago.cs`, `frmCobroQR`);
  - API de RENIEC;
  - `Docs/PAGOS_PASARELA.md` y `README_PASARELA_PAGOS.md`.
- La rama más avanzada de Gustavo (`sol-falta-los-pagos`) está contenida entera en `Trabaja-aqui-Yadhi`, así que no se perdió nada.
- `main` todavía no tiene nada de esto.

### 2. Actualización de la copia local
- Los cambios locales sin commitear se guardaron en un stash (`local antes de pull MP+RENIEC (06/12)`).
- `git pull --ff-only` trajo los 7 commits sin conflictos.
- Se recuperó del stash solo `Docs/ASISTENTE_IA.md`.
- `App.config` y `frmPagos` se quedaron con la versión de Yadhira.

### 3. Compilación
- Fallaba porque faltaba el paquete **QRCoder** (`error CS0246`).
- Se arregló restaurando los paquetes NuGet: en Visual Studio, clic derecho en la solución → *Restaurar paquetes NuGet* (o `MSBuild /t:Restore /p:RestorePackagesConfig=true`).
- Ahora la solución compila completa.

### 4. Error de conexión: `Cannot open database "DentoTacna_DB"`
- **Causa:** el commit de RENIEC (`c921f36`) cambió `CapaDatos/clsConexion.cs` para usar una cadena escrita en el código (`server=DESKTOP-BKJ5KNS; database=DentoTacna_DB`). Esa cadena:
  - apunta a la PC de un compañero;
  - usa el nombre de base con guion bajo, que no coincide con el del script (`DentoTacnaDB`).
- **Arreglo:** `clsConexion.cs` vuelve a leer la cadena `DentoTacnaDB` de `App.config`. Cada integrante cambia solo su `App.config` y nunca el código.

### 5. Script único de base de datos: `BaseDatos/DentoTacnaDB_Completo.sql`
- **Motivo:**
  - `USP_RegistrarPaciente has too many arguments`: la base local se había creado antes de que se agregara `@FechaVerificacionReniec`.
  - `Could not find stored procedure 'USP_ListarMetodosPago'`: faltaba ejecutar `Pagos_Pasarela.sql`.
- **Qué hace:** une `DentoTacnaDB.sql` + `Pagos_Pasarela.sql` + `DatosPrueba.sql` en un solo archivo:
  - **Sección 0:** borra `DentoTacnaDB` si existe, la crea de nuevo y entra en ella. Ya no hace falta elegir la base ni usar `-I`.
  - **Tabla `Pago`:** ya trae `ReferenciaPasarela` y el índice único `UQ_Pago_ReferenciaPasarela`.
  - **Catálogo de métodos de pago:** incluye el 6, *Mercado Pago*.
  - **Procedimientos de Pagos:** van en la sección de procedimientos, no como parche al final.
  - **Sección 13:** datos de prueba.
  - **Sección 14:** consulta de verificación.
- El odontólogo de ejemplo se crea como **Gustavo Vargas** (antes "Gustavo Por completar").
- **Uso:**
  ```
  sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -b -i BaseDatos\DentoTacnaDB_Completo.sql
  ```
  O abrirlo en SSMS o Visual Studio y ejecutarlo con F5.
- **Probado** en la PC de Gustavo: el login entra y en Pagos aparecen los pagos de prueba (R-000001 y R-000002, total del día S/ 285.00).
- Los scripts anteriores siguen en el repo hasta que el equipo confirme el nuevo.

### 6. Cuentas de prueba (del script)
| Rol | Usuario | Clave |
|---|---|---|
| Administrador | `Jesus` | `jesus123` |
| Recepcionista | `Yadhira` | `yadhira123` |
| Odontólogo | `Gustavo` | `gustavo123` |

El rol elegido en el combo tiene que coincidir con el de la cuenta.

### 7. Configuración de Mercado Pago (modo prueba)
- Se creó la aplicación `DentoTacna_gus` en mercadopago.com.pe/developers, con **Checkout Pro** y la **API de Preferences** (la que usa `clsMercadoPago.cs`). Mercado Pago avisa que esa API será descontinuada; queda como pendiente.
- El Access Token **de prueba** se guardó en la variable de entorno de Windows `MERCADOPAGO_ACCESS_TOKEN` con `setx`, y luego se reinició Visual Studio. El token no va en el código.
- **Para pagar un QR de prueba:**
  - usar una cuenta de prueba **Comprador** y las tarjetas de prueba;
  - titular `APRO` → el pago se aprueba;
  - titular `OTHE` → el pago se rechaza.
- **Probado:** se registró un pago de S/ 20 con QR en modo prueba (dinero ficticio).
- **Producción:**
  - se activa en *Credenciales de producción*; pide industria, sitio web, términos y captcha;
  - el sitio puede ser la URL del repositorio;
  - después se ejecuta `setx` con el token de producción.
  - El dinero llega a la cuenta dueña de la aplicación, menos la comisión.
  - Las devoluciones se hacen desde Mercado Pago (*Actividad → pago → Devolver dinero*).

### 8. Aclaraciones de uso encontradas al probar
- **"Marque al menos un cargo para cobrar":** cada pago se aplica a un cargo del plan de tratamiento. Si el paciente no tiene plan, no se puede cobrar.
- **Botón "Cobrar con QR" gris:** se activa solo si hay token **y** hay al menos un cargo marcado (`frmPagos.cs:319`).

### Archivos tocados
- `CapaDatos/clsConexion.cs`: vuelve a leer `App.config`.
- `BaseDatos/DentoTacnaDB_Completo.sql`: nuevo.
- `Docs/BITACORA_GUSTAVO.md`: este archivo.

### Pendientes
- [ ] **Urgente:** revocar el token de RENIEC que está escrito en `CapaNegocio/clsReniec_N.cs` (subido en `c921f36`) y leerlo de una variable de entorno, por ejemplo `RENIEC_TOKEN`.
- [ ] Commitear y subir el arreglo de `clsConexion.cs` y el script único; avisar al equipo que no vuelvan a poner su servidor en el código.
- [ ] Cuando el equipo confirme el script único, borrar `DentoTacnaDB.sql`, `Pagos_Pasarela.sql` y `DatosPrueba.sql` y actualizar `README.md`, `LOGIN_ROLES.md` y `PAGOS_PASARELA.md`.
- [ ] `frmPagos`:
  - desactivar "Cobrar" cuando no hay cargos marcados;
  - mostrar el vuelto solo con Efectivo (hoy muestra vuelto con Yape cuando no hay cargo).
- [ ] Anular pagos: la columna `Pago.Anulado` existe, pero no hay pantalla.
- [ ] Imprimir el recibo de pago.
- [ ] Revisar los cobros QR que se aprueban después de cerrar la ventana (estado "en proceso").
- [ ] Odontograma, consentimiento e imágenes del paciente: no se guardan en la BD (`TODO` en `frmPacientes.cs`).
- [ ] Reportes de caja y de deudas.
- [ ] PR de `Trabaja-aqui-Yadhi` hacia `main`.
- [ ] Más adelante: pasar `clsMercadoPago.cs` a la API de Orders.

---

## 06/12/2026 — Revisión del Documento de Visión (`Informe_Vision_FaltaRevisar_DentoTacna.docx`)

Se comparó el informe con el código actual de `Trabaja-aqui-Yadhi` (incluidos los cambios locales sin commitear).

**Coincide con el código:** 8 formularios; matriz de roles de `PuedeAbrir`; 26 tablas y 6 vistas; PBKDF2-SHA256 (sal 16 B, hash 32 B, 600 000 iteraciones, clave mínima 8); motivo ≤ 200 y diagnóstico ≤ 300; rangos del asistente 31/366 días; QR en PEN, 2 decimales y sin exceder el saldo; reparto en orden de `clsPago_N.Repartir`; transacción en `clsPago_D`; índice único `UQ_Pago_ReferenciaPasarela`; Guna.UI2 2.0.5.1 y QRCoder 1.4.3; odontograma, consentimiento y archivos sin guardar en BD.

**Desactualizado en el informe:**
- Dice que `clsConexion` usa una cadena fija y que la lectura de `App.config` está comentada. Ya se corrigió en local: lee `DentoTacnaDB` de `App.config` (LocalDB por defecto). Falta commitearlo.
- Los pasos de instalación mandan ejecutar 3 scripts por separado. Ahora existe `BaseDatos/DentoTacnaDB_Completo.sql`, que crea la base y lo hace todo de una vez.
- No menciona el modelo del asistente (`claude-haiku-5-5`) ni las cuentas de prueba.

**Observaciones para el informe:** la portada tiene campos sin llenar (curso, docente, integrantes); falta el ítem "a)" en la sección 9; el aviso "Consentimiento guardado" engaña porque no se guarda nada; el `TODO` de archivos menciona `PacienteImagen`, pero la tabla se llama `PacienteArchivo`.

---

## 06/12/2026 — Resumen de la versión final del Asistente IA

- Se creó `Docs/ASISTENTE_IA_RESUMEN.md`, un archivo aparte con el resumen de cómo quedó el asistente:
  qué es, cómo funciona (Claude Haiku 5.5 + respaldo por palabras clave), las 12 herramientas agrupadas por tema,
  qué no puede hacer a propósito, los pasos que se hicieron en orden, cómo activar la IA en una PC y lo pendiente.
- `Docs/ASISTENTE_IA.md` (la bitácora detallada) no se cambió.

### Corrección del informe (conexión e instalación)
- **Archivo nuevo:** `Downloads/Informe_Vision_DentoTacna_corregido.docx`. El original no se modificó.
- **Secciones corregidas:**
  - 3.3: la instancia se indica en `App.config`.
  - 4.3: la entrega usa SQL Server local (LocalDB o instancia local) con autenticación de Windows; `clsConexion` lee `App.config`; Azure es opcional. Se agregó el modelo `claude-haiku-5-5`.
  - 4.4: costo de la base (LocalDB y Express no tienen costo de licencia).
  - 4.5, pasos 2 y 3: se ejecuta un solo script, `DentoTacnaDB_Completo.sql`, y la conexión se configura en `App.config`.
  - 6: se reescribió el párrafo de la conexión.
  - 9c: fila de SQL Server.
  - Recomendación 2: solo queda pendiente la credencial de RENIEC.
  - Bibliografía: se agregó el script único.
- **Comentarios del revisor resueltos y borrados:** 4, 5, 8, 9, 10, 17 y 19, los de "confirmar servicio y autenticación". También se quitó su resaltado celeste. Quedan 18 comentarios: portada, costos, licencia, prioridades, pruebas de carga y capturas.
- **Comprobación:** Word lo abrió sin errores (21 páginas) y se revisó el PDF exportado.
- **Ojo:** el informe describe ahora el `clsConexion` que lee `App.config` y el script único, que siguen **sin commitear**. Hay que subirlos para que el informe coincida con GitHub.

### Informe: sección 2.1 "Oportunidad de negocio" reescrita
- **Archivo:** `Downloads/Informe_Vision_DentoTacna_corregido_v2.docx`. No se pudo sobrescribir la v1 porque estaba abierta en Word.
- **Cambio:** el párrafo único pasa a tres párrafos:
  1. el problema: agenda, historia clínica y caja separadas;
  2. un ejemplo por cada rol;
  3. el beneficio no se ha medido, con tres indicadores que se pueden obtener: tiempo para responder una consulta de saldo, saldo pendiente al cierre del mes y citas de mañana con recordatorio.
- No se usó la "inasistencia" como indicador porque `EstadoCita` no tiene ese estado.
- Se mantiene el comentario 3 del revisor ("si se midió el beneficio…"), anclado a la frase "El beneficio todavía no se ha medido".

---

## 06/12/2026 (noche) — Cambios nuevos de Yadhira: Azure SQL, webhook y script unificado

### Qué llegó
No hay una rama nueva. Yadhira subió 2 commits a `Trabaja-aqui-Yadhi`:
- `90dfc34` Azure SQL + webhook de Mercado Pago; scripts de base unificados.
- `562da06` Add files via upload.

Contenido:
- **`BaseDatos/DentoTacnaDB.sql` unificado:**
  - borra y crea la base, e incluye Pagos, RENIEC y los datos de prueba;
  - se borraron `Pagos_Pasarela.sql` y `DatosPrueba.sql`;
  - agrega los procedimientos `USP_RegistrarCobroPendiente` y `USP_RegistrarCobroPendienteDetalle`.
- `BaseDatos/DentoTacnaDB_Azure.sql`: la misma base, para Azure SQL.
- `CapaDatos/clsConexion.cs`: lee la variable de entorno `DENTOTACNA_CONEXION` y, si no existe, la cadena `DentoTacnaDB` de `App.config`.
- `clsPago_D` / `clsPago_N`: guardan el cobro QR como pendiente al generarlo (`mtdRegistrarCobroPendiente`).
- `WebhookMercadoPago/` (Azure Function): registra los pagos QR aunque la app esté cerrada.
- `Docs/AZURE_Y_WEBHOOK.md` y `Docs/README_PASARELA_PAGOS.md`.

### Qué se hizo
- Mi arreglo de `clsConexion.cs` se guardó en un stash (`clsConexion de Gustavo (06/12, reemplazada por la de Yadhira)`) y se usó la versión de Yadhira, que hace lo mismo y además acepta `DENTOTACNA_CONEXION`.
- `git pull --ff-only`: sin conflictos.
- Se mantuvieron sin tocar los archivos propios:
  - `Docs/ASISTENTE_IA.md`, `Docs/ASISTENTE_IA_RESUMEN.md` y esta bitácora;
  - `BaseDatos/DentoTacnaDB_Completo.sql`;
  - el cambio de `frmPagos.Designer.cs`, que es solo la renumeración de estilos que hace el diseñador de Visual Studio.
- **Compilación:** la solución compila completa. `WebhookMercadoPago` no está dentro de la solución.

### Consecuencias
- **`DentoTacnaDB_Completo.sql` quedó desactualizado:** no tiene `USP_RegistrarCobroPendiente`, y con él el cobro QR falla. Desde ahora se usa `BaseDatos/DentoTacnaDB.sql` de Yadhira.
- **La base local hay que recrearla** con el script nuevo para tener los procedimientos de cobro pendiente:
  ```
  sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -b -i BaseDatos\DentoTacnaDB.sql
  ```
- El script de Yadhira vuelve a crear al odontólogo de ejemplo sin el cambio a "Gustavo Vargas". Se cambia desde Mantenimiento › Odontólogos.
- El webhook está configurado en la cuenta de Mercado Pago de Yadhira. Los QR generados con mi token de prueba (`DentoTacna_gus`) se siguen confirmando con el polling de la ventana del QR, no con el webhook.

### Pendientes nuevos
- [ ] Recrear la base local con el `DentoTacnaDB.sql` nuevo.
- [x] Borrar `DentoTacnaDB_Completo.sql`, que ya no estaba al día. Se borró el 06/12/2026; el script vigente es `BaseDatos/DentoTacnaDB.sql`.
- [ ] Para usar la base de Azure: pasarle mi IP a Yadhira y pedirle por privado la cadena para `DENTOTACNA_CONEXION` (ver `Docs/AZURE_Y_WEBHOOK.md`).
- [ ] Sigue pendiente: el token de RENIEC continúa escrito en `CapaNegocio/clsReniec_N.cs`.

### Informe actualizado a la rama nueva (`origin/Trabaja-aqui-Yadhi` @ `562da06`)
- **Commits nuevos de Yadhira:**
  - `90dfc34`: Azure SQL, webhook de Mercado Pago y scripts unificados;
  - `562da06`: `AZURE_Y_WEBHOOK.md` copiado también en la raíz.
- **Qué trae la rama:**
  - `clsConexion` usa la variable `DENTOTACNA_CONEXION` (Azure) y, si no existe, `App.config` (LocalDB).
  - En `BaseDatos` quedan solo `DentoTacnaDB.sql` (local) y `DentoTacnaDB_Azure.sql`: 28 tablas (nuevas `CobroPendiente` y `CobroPendienteDetalle`), 6 vistas y fechas en hora de Perú.
  - Azure Function `WebhookMercadoPago` (.NET 10 aislado, fuera del .sln): firma HMAC-SHA256, `GET /v1/payments`, `USP_RegistrarPagoWebhook` y `USP_CobrosPorRevisar`.
  - Al crear un QR, la app registra el cobro pendiente (`clsPago_D.mtdRegistrarCobroPendiente`).
- **Informe:** `Downloads/Informe_Vision_DentoTacna_corregido_v3.docx` (23 páginas, abre bien en Word).
  - Secciones actualizadas: 1.2, 1.4, 3.3, 4.1 (texto y fila nueva en la tabla), 4.3, 4.4, 4.5 (pasos 2 y 3 y paso 5 nuevo), 5 (modelo de datos y cobro electrónico, con un párrafo nuevo sobre duplicados), 6, 7 (fila "Unicidad del cobro QR"), 8, 9c (fila del webhook), 9d, 9e, conclusiones, recomendación 4 y bibliografía.
  - Se quitaron las referencias a `DentoTacnaDB_Completo.sql`, `Pagos_Pasarela.sql` y `DatosPrueba.sql`.
- **No se tocó:** las imágenes de los diagramas (4.1 y modelo de datos). El de arquitectura dice "SQL Server" y no muestra el webhook.
- **Aviso:** mis cambios locales sin commitear (`clsConexion.cs` y `DentoTacnaDB_Completo.sql`) quedaron obsoletos con esta rama. Antes de hacer `pull` hay que descartarlos o guardarlos en un stash; si no, `clsConexion.cs` dará conflicto.

### Limpieza (06/12/2026)
- Se borró `BaseDatos/DentoTacnaDB_Completo.sql`. Nunca se subió a GitHub, así que no hay nada que quitar del repo.
- En `BaseDatos` quedan solo los scripts de Yadhira: `DentoTacnaDB.sql` (local) y `DentoTacnaDB_Azure.sql`.
- El aviso de la línea anterior ya está resuelto: `clsConexion.cs` es la versión de Yadhira (la mía quedó en un stash) y el script viejo ya no existe.

### Base local recreada con el script de Yadhira (06/12/2026)
- Comando:
  ```
  sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -b -i PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA\BaseDatos\DentoTacnaDB.sql
  ```
  Terminó sin errores (código de salida 0).
- **Resultado:** 28 tablas, 6 vistas, 67 procedimientos, 3 usuarios, 6 métodos de pago, 4 pacientes, 8 citas y 3 pagos.
- **Comprobado:**
  - existen `USP_RegistrarCobroPendiente`, `USP_RegistrarCobroPendienteDetalle`, `USP_ListarMetodosPago` y `USP_RegistrarPaciente`;
  - `@FechaVerificacionReniec` está en los 2 procedimientos de paciente.
- [x] Pendiente "Recrear la base local con el `DentoTacnaDB.sql` nuevo": hecho.
- Falta volver a cambiar "Gustavo Por completar" a "Gustavo Vargas" en Mantenimiento › Odontólogos.

### Conexión a la base de Azure (06/12/2026)
- Se configuró la variable de entorno de Windows `DENTOTACNA_CONEXION` con `setx`, usando la cadena de Azure:
  - servidor `dentotacna.database.windows.net`;
  - base `DentoTacnaDB`;
  - usuario `dentoadmin`.
  - La clave no se anota aquí.
- Con esa variable, `clsConexion` usa Azure en lugar de LocalDB. Para volver a LocalDB:
  ```
  REG delete HKCU\Environment /F /V DENTOTACNA_CONEXION
  ```
  y reiniciar Visual Studio.
- **Requisito:** la IP pública de esta PC tiene que estar en el firewall del servidor SQL de Azure (lo agrega Yadhira).
- [ ] Probar el login en la app contra Azure.
- [ ] Cambiar la clave de `dentoadmin`: se compartió por el chat del asistente.

---

## 07/12/2026 — Informe de Factibilidad reestructurado (FD01)

- Se rehízo el Informe de Factibilidad sobre la plantilla **FD01-EPIS** (portada, control de versiones e índice).
- Todos los títulos usan estilos de encabezado (Título 1 a 4), así que el **índice general es automático** (clic derecho › Actualizar campos).
- Se actualizó el contenido según el código actual:
  - RENIEC ya integrado (`clsReniec_N`);
  - Azure SQL y webhook (`WebhookMercadoPago`);
  - variable `DENTOTACNA_CONEXION`;
  - 28 tablas, 6 vistas y 67 procedimientos;
  - scripts `DentoTacnaDB.sql` y `DentoTacnaDB_Azure.sql`.
- Archivo: `Downloads/Informe_de_Factibilidad_DentoTacna_v1.1.docx` (versión 1.1, 15 páginas). El original no se modificó.
- [ ] Completar lo resaltado en amarillo: docente, códigos, segundos apellidos, fechas oficiales, horas y costos reales, aprobación y capturas del anexo.
- [ ] **Riesgo detectado:** el token de la API de DNI está escrito en `CapaNegocio/clsReniec_N.cs`. Hay que pasarlo a configuración o variable de entorno y regenerarlo.

### Informe v4: capturas de Azure y datos del equipo
- **Archivo:** `Downloads/Informe_Vision_DentoTacna_corregido_v4.docx` (24 páginas).
- **Fuentes:**
  - `azure caps.docx`: capturas de la creación del servidor, la base, el firewall, la Function App, sus variables y el webhook en Mercado Pago;
  - captura de *Copias de seguridad*;
  - respuestas de Gustavo: el sistema cobra con dinero real, el webhook ya registró un pago con la app cerrada y se aceptan las horas estimadas.
- **Cambios:**
  - Portada: curso Programación II, docente Ing. Natividad Quispe Paredes, integrante Vargas Calizaya, Gustavo Adolfo (2023078684).
  - 2.1: estimación de beneficio (unos S/ 150 al mes) frente al costo de Azure (6,86 USD, unos S/ 26).
  - 4.4: párrafo inicial, las 3 celdas de la tabla (180 h × S/ 15 = S/ 2 700; plan Básico de 6,86 USD; modo productivo con dinero real) y párrafo final.
  - 4.5: licencias (QRCoder MIT; Guna comercial) y evento "Pagos (legacy)" en modo productivo.
  - 5: se agregó que el pago con la app cerrada ya se comprobó.
  - 6: se reorganizó en 3 párrafos (dependencias, permisos y credenciales, capacidad y recuperación con 5 DTU, 2 GB, copias de seguridad con redundancia local y Application Insights).
  - Recomendación 4 actualizada.
- **Comentarios resueltos y borrados:** 0, 1, 2, 3, 6, 7, 16, 18 y 24. Quedan 9: el 11 (prioridades), del 12 al 15 (revisado/aprobado por) y del 20 al 23 (capturas del anexo).
- **Sin confirmar:**
  - los días de retención de las copias: la captura no los muestra, así que no se puso la cifra;
  - las licencias de QRCoder y Guna: no se revisaron en NuGet.
- **Seguridad:** `azure caps.docx` trae la contraseña del servidor en texto plano. Se recomendó cambiarla y no usarla en el informe.

---

## 07/12/2026 — Guía para que otro integrante active el Asistente IA

- Se creó `Docs/ASISTENTE_IA_ACCESO.md`: requisitos, cómo conseguir la API key (que Gustavo cree una por persona o crear una propia), `setx ANTHROPIC_API_KEY`, reiniciar Visual Studio, cómo comprobar el modo "Claude Haiku 5.5", problemas comunes, cómo quitar o revocar la key y qué datos se envían a la IA.
- Se verificó que `DentoTacnaDB.sql` y `DentoTacnaDB_Azure.sql` traen los 13 `USP_IA_*`, así que no hace falta ningún script extra.
- La key se comparte solo por privado; no va en el código ni en GitHub.

## 07/12/2026 — Lista de capturas para el informe

- Se creó `Docs/INFORME_CAPTURAS.md` con las capturas que debe llevar el informe de la parte de Gustavo: arquitectura y conexión, Pacientes, Citas, Atenciones, Panel principal y Asistente IA.
- Para cada módulo hay capturas de código (clase, método y número de línea; procedimientos SQL) y de funcionamiento (qué hacer en la app y qué debe verse), y al final una lista de las imprescindibles.
- Antes de tomarlas: crear citas para hoy y mañana (si no, el panel sale vacío) y no mostrar la API key ni cadenas con clave.

## 07/12/2026 — Sin comentarios en las clases de Pacientes (para las capturas)

- A pedido de Gustavo, se quitaron todos los comentarios (`//` y `/// <summary>`) de `CapaEntidad/clsPaciente.cs`, `clsAnamnesis.cs` y `clsPlanDetalle.cs`, `CapaDatos/clsPaciente_D.cs` y `CapaNegocio/clsPaciente_N.cs`, para que las capturas 2.1 a 2.4 del informe salgan limpias. No se cambió nada del código.
- La solución compila sin errores.
- En `INFORME_CAPTURAS.md` se actualizaron las líneas: `mtdGuardarAnamnesis` pasó a la ~96 y `mtdGuardarPaciente` a la ~85.

## 07/12/2026 — Sin comentarios en frmPacientes.cs

- Se quitaron los comentarios de `frmPacientes.cs` (40 líneas, todas de comentario; ninguno estaba dentro del código ni de un texto). El código no cambió y la solución compila sin errores.
- En `INFORME_CAPTURAS.md`, `btnAgregarAtencion_Click` (captura 4.3) pasó a la línea ~1134.
- Visual Studio tenía `frmPacientes.cs` abierto y lo guardó encima, con los comentarios otra vez. Se volvieron a quitar y compila. Si VS pregunta si recargar el archivo, hay que responder **Sí** y no guardar la versión vieja.

## 07/12/2026 — Limpieza de frmPacientes.cs (código de relleno y configuración al Designer)

`frmPacientes.cs` pasó de 1296 a 1266 líneas. Lo que hace la pantalla no cambió, salvo la corrección del punto 4.

1. **Pasó al Designer** (`frmPacientes.Designer.cs`) lo que era solo configuración:
   - `TabStop = false` de N.° historia, Edad, Paciente del consentimiento y Saldo del plan;
   - `ShowCheckBox` de la fecha de nacimiento;
   - "A cuenta" con "0.00" y deshabilitado;
   - los `MaxLength`: Otros 500, descripción del plan 500, pieza del plan 2 (el Designer decía 4 y el código lo cambiaba a 2), motivo 200, diagnóstico 300, procedimiento 1000.
2. **Eventos conectados en el Designer** en vez de por código (antes eran lambdas `+=` en el constructor y en los `Preparar*`):
   - `tabPaciente.Selecting`, la fecha de nacimiento, Enter en buscar, el filtro de programa y el tipo de documento;
   - "Firmado", el texto "Otros" de la anamnesis;
   - el dibujo, clic, cursor y redimensión del odontograma;
   - el botón "Abonar" y el color de "Pagado" del plan, el tratamiento y el total del plan;
   - la cita de la nueva atención.

   Se eliminó `PrepararAtencion()`, que quedó vacío.
3. **Relleno eliminado:**
   - `CargarImagenes(bool ejemplo)` con 3 imágenes de ejemplo fijas ("Periapical pieza 14"…) que nunca se usaban, y el parámetro `foto` de `Miniatura`, que solo servía para esas imágenes;
   - tres manejadores `KeyPress` idénticos, que quedaron en uno solo (`SoloDigitos_KeyPress`) para teléfono y DNI del responsable.
4. **Corrección:** el N.° de documento solo aceptaba dígitos, y eso impedía escribir un RUT ("12.345.678-K"), un carnet o un pasaporte. Ahora solo exige dígitos cuando el tipo es DNI; para los demás acepta letras, números, "-" y ".".
5. **Pruebas:**
   - compila sin errores;
   - el formulario se creó con datos de la BD desde un programa de prueba (sin mostrarlo): abre a María Elena; los valores del Designer son los esperados; al cambiar la fecha la edad se recalcula (10 años); al elegir un tratamiento el total y el saldo se llenan (180.00);
   - con DNI acepta "5" y rechaza "K"; con RUT acepta "5", "K" y "-" y rechaza "@".
6. En `INFORME_CAPTURAS.md`, `btnAgregarAtencion_Click` (captura 4.3) pasó a la línea ~1120.
7. **No se tocaron** "Guardar odontograma" y "Guardar consentimiento": solo muestran el aviso de guardado sin guardar nada, porque esas tablas aún no se usan. Están anotados como pendientes en `PACIENTES_CITAS_ATENCIONES.md`.

## 07/12/2026 — Sin comentarios en las clases de Citas

- Se quitaron los comentarios de `CapaNegocio/clsCita_N.cs` (14 líneas) y `CapaEntidad/clsCita.cs` (7 líneas), para las capturas 3.3 y 3.4. Todos eran comentarios de línea completa; el código no cambió y compila sin errores.
- En `INFORME_CAPTURAS.md`: `mtdGuardarCita` pasó a la línea ~60 y `MensajeCruce` a la ~157.
- Después, también se quitaron de `CapaDatos/clsCita_D.cs` (6 líneas: 4 `/// <summary>`, un separador "Auxiliares" y una línea en blanco que sobraba). Compila sin errores.
- También se quitaron de la capa de presentación, `frmCitas.cs`: 12 comentarios (5 `/// <summary>`, 3 separadores de sección, 3 notas de línea completa y uno al final de una línea), más 3 líneas en blanco que sobraban. `frmCitas.Designer.cs` no se tocó porque sus comentarios los genera Visual Studio. Compila sin errores.
- Se quitaron los comentarios de `CapaNegocio/clsAtencion_N.cs` (10 líneas: el resumen de la clase, los de los dos métodos y una nota dentro de `mtdRegistrarAtencion`), para la captura 4.2. Compila sin errores. En `INFORME_CAPTURAS.md`, `mtdRegistrarAtencion` pasó a la línea ~36.
- Se quitaron los comentarios de `CapaNegocio/clsPanel_N.cs` (15 líneas: todos `/// <summary>`, de la clase, de las dos constantes y de seis métodos), para la captura 5.2. Compila sin errores. En `INFORME_CAPTURAS.md`, `mtdProximaCita` pasó a la línea ~47.
- Se quitaron los comentarios de `frmPrincipal.cs`, para la captura 5.3: 31 comentarios (resúmenes `/// <summary>`, 6 separadores de sección, notas de línea completa y 2 al final de una línea), más las líneas en blanco que sobraban, en total 37 líneas menos. Solo queda el `//` de la dirección `https://wa.me/`, que es parte del código. Compila sin errores. En `INFORME_CAPTURAS.md`, `CargarPanelPrincipal` pasó a la línea ~187.
- Se quitaron los comentarios de `CapaNegocio/ProveedorClaude.cs`, para las capturas 6.2 y 6.3: el resumen largo de la clase, los `/// <summary>`, los separadores de sección, las notas de línea completa y 6 al final de una línea; en total 36 líneas menos. Compila sin errores. En `INFORME_CAPTURAS.md`: el modelo quedó en la línea ~20, las herramientas en ~146–193 y el bucle de *tool use* en ~95.
- Se quitaron los comentarios de `CapaNegocio/clsAsistente_N.cs`, para la captura 6.4: el resumen de la clase, los `/// <summary>`, los separadores de sección, las notas de línea completa y 4 al final de una línea; en total 47 líneas menos. Compila sin errores. En `INFORME_CAPTURAS.md`, `mtdResponderAsync` pasó a la línea ~95.
- Se quitaron los comentarios de `CapaDatos/clsAsistente_D.cs`, para la captura 6.5: el resumen de la clase, los `/// <summary>` de cada método y el separador "Auxiliares"; en total 14 líneas menos. Compila sin errores. El informe no indica líneas de este archivo, así que no cambió.

## 07/12/2026 — Validación de las capturas del informe general

- Se revisaron las 272 capturas (`Capturas IA.docx`, `CAPS PASARELA DE PAGOS.docx` y `Capturas.rar`) contra el proyecto y `INFORME_CAPTURAS.md`. El resultado está en `Docs/VALIDACION_CAPTURAS_INFORME.md`.
- El código está casi completo; faltan sobre todo ejecuciones: Citas, Atenciones y Panel principal no tienen ninguna.
- Datos sensibles en las capturas: el token de RENIEC (R56), el token de Mercado Pago y la cadena de Azure (P84). El token de RENIEC también está fijo en `CapaNegocio/clsReniec_N.cs:14`.

## 07/12/2026 — Token de RENIEC en variable de entorno

- `CapaNegocio/clsReniec_N.cs` ya no tiene el token escrito. Lo lee de la variable de entorno `RENIEC_API_TOKEN` (constante `VariableToken`, propiedad `HayToken`), igual que `clsMercadoPago` con `MERCADOPAGO_ACCESS_TOKEN`.
- Si falta la variable, `ConsultarDni` lanza `InvalidOperationException` con el nombre de la variable, y `frmPacientes` lo muestra como "Error al consultar RENIEC: Falta la variable de entorno RENIEC_API_TOKEN…". El resto de la ficha funciona igual.
- Configuración en cada PC (después, cerrar y volver a abrir Visual Studio): `setx RENIEC_API_TOKEN "PEGAR_AQUI_EL_TOKEN"`.
- **Pendiente:** el token anterior quedó en el historial de git (commit `c921f36`, "Implementacion de API de Reniec"), así que hay que revocarlo en endpoint.pe y crear uno nuevo. El ZIP de la raíz no lo contiene.
- Compila sin errores (los 4 proyectos).

## 07/12/2026 — Informe general del proyecto en Word

- Se generó `Docs/Informe_Proyecto_DentoTacna.docx` (210 páginas, 264 figuras, 9 tablas) con la estructura de la guía maestra: carátula UPT, índice con páginas reales, introducción, información del proyecto, procedimiento por módulo (arquitectura, BD, login, principal, mantenimiento, pacientes, citas, atenciones, pagos/pasarela, asistente IA), conclusiones y referencias.
- Tablas de componentes armadas desde los `Designer.cs`; cada imagen con "Figura N:" y "Nota:".
- Capturas con datos sensibles tapadas (token RENIEC, valores de variables de entorno, correo).
- Pendiente: completar el nombre y código del integrante que quedó como `[Apellidos, Nombres] ([Código])`.

## 08/12/2026 — Diapositivas de presentación mejoradas

- Se rehízo la presentación del proyecto (23 diapositivas) como deck de Claude: https://claude.ai/artifact/Crxk8prV4fkdRE3A5JaD4s (se descarga como PowerPoint o PDF).
- Cambios frente a la versión anterior (19 diapositivas): carátula con UPT, curso, los tres integrantes y la Ing. Natividad Quispe Cáceres; capturas reales del sistema (login, panel, RENIEC, citas, QR, ventas en Mercado Pago, asistente, diagrama de clases); diapositivas nuevas de panel principal y de citas/atenciones; requerimientos funcionales separados en 3 tablas por tema; cierre con «Gracias / ¿Preguntas?»; notas del orador.
- Se quitó de «Siguientes pasos» mover el token de RENIEC, porque ya está en una variable de entorno.

## 08/12/2026 — Comentarios por bloques en todo nuestro código

- A pedido, se agregaron comentarios cortos y fáciles de explicar (estilo `// obtiene los pagos realizados en un día`), en vez de los `/// <summary>` largos que se habían quitado:
  - una línea al inicio de cada método que dice qué hace;
  - una línea antes de cada bloque importante (validar, guardar, recargar la grilla, etc.);
  - una línea antes de las clases, constantes y campos que no se entienden solos.
- **Archivos (16):** `clsPaciente`, `clsAnamnesis`, `clsPlanDetalle`, `clsCita` (Entidad); `clsPaciente_D`, `clsCita_D`, `clsAsistente_D` (Datos); `clsPaciente_N`, `clsCita_N`, `clsAtencion_N`, `clsPanel_N`, `clsAsistente_N`, `ProveedorClaude` (Negocio); `frmPacientes`, `frmCitas`, `frmPrincipal` (Presentación). En total 429 comentarios.
- No se cambió ninguna línea de código, solo se agregaron comentarios. Compila sin errores.
- Los comentarios de "Guardar odontograma" y "Guardar consentimiento" dicen que aún no se guardan en la BD (siguen pendientes).
- En `INFORME_CAPTURAS.md` se actualizaron las líneas de las capturas 2.3, 2.4, 3.3, 4.2, 4.3, 5.2, 5.3, 6.2, 6.3 y 6.4.
- **Segunda pasada, asistente IA:** se completaron los comentarios que faltaban en `clsRespuestaAsistente`, `IProveedorIA`, `clsAsistente_N` (propiedad `ProveedorIA`, historial, formatos de hora/fecha/texto), `ProveedorClaude` (parámetros repetidos y lectores `Leer*`) y se comentó por bloques todo `frmAsistente` (burbujas, avatar, tabla, estado, envío, chips). El `/// <summary>` de `Responder` pasó a `//` cortos. Sin cambios de lógica; compila sin errores.

## 08/12/2026 — Documento explicativo: Asistente IA, API de Claude y Pacientes/Citas/Atenciones

- Se creó `Docs/EXPLICACION_IA_Y_PACIENTES.md`, para entender y exponer el trabajo desde cero (no es bitácora):
  - **Parte 1, Asistente IA:** recorrido de una pregunta, capas, las 6 vistas que usa, los 13 `USP_IA_*` explicados uno por uno, cómo se implementó la API de Claude (SDK, API key, petición, instrucciones del sistema, definición de herramientas, ciclo de *tool use*, manejo de errores, memoria y conversión de la respuesta), respaldo por palabras clave, formulario y seguridad.
  - **Parte 2:** Pacientes (procedimientos, validaciones y API de RENIEC), Citas (`fn_CrucesCita`, candado `sp_getapplock`), Atenciones (transacción atención + cita) y Panel principal.
  - **Anexo:** errores 50001–50003, lista de procedimientos por módulo y variables de entorno.
- Se armó leyendo el código y el script actuales (`DentoTacnaDB.sql`), no solo las bitácoras. Diferencia encontrada: el asistente ya guarda el historial por usuario (`SesionUsuario.Actual`), aunque `ASISTENTE_IA.md` todavía lo tiene como pendiente.
- Solo documentación; no se cambió código.
- **Agregado:** sección 5.12 "Cómo cambiar Claude por otra IA" en `EXPLICACION_IA_Y_PACIENTES.md`: qué no cambia (formulario, datos, `USP_IA_*`, entidad), los 4 pasos para cambiar de proveedor (clase nueva con `IProveedorIA`, una línea en la propiedad `ProveedorIA` de `clsAsistente_N`, los `catch` de Anthropic, NuGet y variable de entorno) y el requisito de que la nueva IA soporte *tool use*. Se aclaró que `clsAsistente_N` todavía conoce a Anthropic en esos dos puntos.

## 08/12/2026 — Informe de Factibilidad v1.2 (datos del equipo y costos reales)

- **Archivo:** `Downloads/Informe_de_Factibilidad_DentoTacna_v1.2.docx` (15 páginas). La v1.1 no se modificó.
- **Datos dados por Gustavo:** docente Ing. Natividad Quispe Paredes; integrantes y códigos (Orbegozo Miranda 2024082174, Vargas Calizaya 2023078684, Vargas Maquera 2024081607); fechas oficiales del 20/11 al 08/12/2026; se hizo una entrevista; roles correctos; costos solo de luz, Azure y API de Anthropic; trabajo aportado por los integrantes (no remunerado).
- **Cambios:**
  - portada, versión 1.2 y nueva fila en el control de versiones;
  - 1.2: fechas oficiales y tabla de fases (20/11 – 08/12);
  - 3.1: se dice que hubo entrevista (los detalles quedan en amarillo);
  - 4.2: sin impresiones, útiles ni internet. Luz S/ 9,36 (180 h × 0,065 kW × S/ 0,80/kWh), Azure SQL S/ 25,73 (6,86 USD, crédito de estudiante), Anthropic S/ 3,75 (< 1 USD). Tipo de cambio S/ 3,75;
  - personal: 180 h × S/ 15 = S/ 2 700 (36 + 108 + 36 h; 60 h por integrante), las mismas horas aceptadas en el informe v4;
  - total S/ 2 738,84; desembolso real S/ 13,11;
  - financiero recalculado: B/C 1,12, VAN S/ 494,07, TIR 19,99 %; sensibilidad −S/ 1 744,10.
- **Queda en amarillo:** "Aprobado por", detalles de la entrevista, responsable designado, supuestos del beneficio y las 4 capturas del anexo.
- **Ajuste del mismo día (v1.2):**
  - "Aprobado por: el equipo de desarrollo, 08/12/2026";
  - 3.1: la entrevista fue al doctor a cargo de la clínica DentoTacna (no dio su nombre); la fecha y los hallazgos quedan en amarillo;
  - 4.3: cada integrante da soporte y respaldo a su área, según los roles del 4.2.4 (Gustavo: base de datos, acceso, citas/atenciones y asistente IA).
- **Cambio de nombre y versión:** a pedido de Gustavo, el informe queda como **versión 1.0** (una sola fila en el control de versiones, 08/12/2026). Archivo: `Downloads/Informe_de_Factibilidad_DentoTacna.docx`; se quitó el `_v1.2`.
  - Se quitó la frase "Los textos resaltados en amarillo…" de la introducción.
  - Entrevista: 20/11/2026, al doctor a cargo de DentoTacna. Faltan los hallazgos (en amarillo).
- **Entrevista incorporada (08/12/2026):** se transcribió en la PC (Whisper, sin enviar el audio a ningún servicio) el audio de WhatsApp de la entrevista al doctor (2 min 37 s).
  - 3.1: hallazgos en viñetas: historias en Excel cuya numeración se rompe al pasar un paciente a ortodoncia; contenido de la ficha; pagos en efectivo, tarjeta y Yape/Plin; prioridad administrativa (RENIEC, pasarela, agenda, asistente que avisa); imágenes y radiografías a futuro; el doctor no está todo el día.
  - 4.1.2: la falta de guardado de archivos se vincula con el pedido de radiografías.
  - 5.1.2: los supuestos quedan como "estimados por el equipo", porque el doctor no dio cifras; se quitó el amarillo.
  - Índice actualizado en Word (16 páginas). Solo quedan en amarillo las 4 capturas del anexo.
