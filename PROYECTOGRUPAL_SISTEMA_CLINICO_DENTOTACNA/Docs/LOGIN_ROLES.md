# Login real, roles y auditoría

Bitácora de la integración del login de Jesús (rama `solucion-dentotacna-limpia`) en `integracion-tratamientos`.
Fecha: 01/12/2026.

## De dónde viene

La rama `solucion-dentotacna-limpia` es una copia de esta rama en el commit `58be096` (Asistente IA 2.1)
con los cambios de Jesús encima. No comparte historial con esta rama, así que no se hizo `git merge`:
se trajeron a mano solo las partes de login y se adaptaron.

| Traído | Cómo |
|---|---|
| `CapaDatos/clsAcceso_D.cs` | Igual que en la rama de Jesús |
| `CapaNegocio/clsAcceso_N.cs` | Igual que en la rama de Jesús |
| `CapaEntidad/SesionUsuario.cs` | De Jesús + `SesionUsuario.Actual` (sesión abierta, para la auditoría) |
| `frmLogin.cs` | De Jesús + fija/limpia `SesionUsuario.Actual` |
| Menú por rol en `frmPrincipal.cs` | Copiado a mano sobre nuestro `frmPrincipal` (los dos lo habíamos cambiado) |
| Procedimientos de acceso | Sección 11 de `BaseDatos/DentoTacnaDB.sql` ("Seguridad"), **sin** `CREATE DATABASE` ni `USE` |
| Cuentas iniciales | Sección 12 (Datos iniciales) del mismo script |

**No se trajo:** su `clsConexion` (tenía el servidor escrito en el código), sus capas de Odontólogo y
Tratamiento (devuelven `DataTable` y quitan campos que usan Citas y Pacientes), su `frmMantenimiento`,
`.github/copilot-instructions.md` ni las carpetas `bin/` y `obj/`.

## Cómo funciona

- **Hash:** PBKDF2-HMAC-SHA256, 600 000 iteraciones, sal aleatoria de 16 bytes por cuenta, 32 bytes de hash.
  Se compara en tiempo constante. Lo calcula `clsAcceso_N`; la BD solo guarda `Sal`, `ClaveHash` e `IteracionesClave`.
- **Columna nueva:** `Usuario.IteracionesClave` (NULL = clave antigua o pendiente → esa cuenta no puede ingresar).
- **Ingreso con dos validaciones** (como el login de `main`, pero el combo sí se valida):
  1. **Rol:** el login tiene el combo Rol (cargado con `USP_ListarRoles`). `USP_AccesoBuscar(@NombreUsuario, @IdRol)`
     solo devuelve la cuenta si su rol es el elegido, y `clsAcceso_N.Validar` lo vuelve a comprobar.
  2. **Credenciales:** usuario activo (sin distinguir mayúsculas; un odontólogo solo entra si su odontólogo vinculado
     está activo) y clave igual al hash. `USP_AccesoRegistrar` guarda `UltimoAcceso`.
  Si falla cualquiera, el mensaje es el mismo: "Rol, usuario o contraseña incorrectos".
- **Administración de cuentas (solo Administrador, la BD lo vuelve a verificar):** `USP_UsuariosParaAdministrar`,
  `USP_GuardarUsuario`, `USP_CambiarEstadoAdministrativo`. Las usa la pestaña Usuarios de Mantenimiento.
- **Contraseña mínima: 8 caracteres** (`clsAcceso_N.ClaveMinima`), al crear una cuenta o cambiar su clave.
  Las cuentas que ya existen siguen entrando con su clave actual.

## Mantenimiento › Usuarios

Antes mostraba usuarios inventados de `DatosDemo` y "Guardar" solo cambiaba la tabla en pantalla.
Ahora (solo cambió el código de la pestaña Usuarios en `frmMantenimiento.cs`; Odontólogos y Tratamientos quedaron igual):

- **Tabla:** cuentas reales (usuario, nombre, rol, último ingreso, estado).
- **Rol:** Administrador, Recepcionista u Odontólogo. **Odontólogo vinculado** solo se habilita con rol Odontólogo
  y lista los odontólogos activos (se relee al cargar la pestaña).
- **Contraseña:** obligatoria en una cuenta nueva; al editar, vacía = se conserva la actual. Se guarda como hash.
- **Guardar:** crea o actualiza con `clsAcceso_N.GuardarUsuario`.
- **Activar / Desactivar:** el botón cambia según la cuenta; la casilla "Activo" ahora solo muestra el estado.
- **Reglas de la BD que se muestran como aviso:** usuario repetido (sin distinguir mayúsculas), rol Odontólogo sin
  odontólogo activo, desactivar la propia cuenta, quitarse el rol de Administrador.
- **El hash tarda ~0,5 s a propósito**, por eso `frmLogin` valida con `Task.Run` y desactiva el botón mientras tanto.

## Permisos por rol (`frmPrincipal.PuedeAbrir`)

| Módulo | Administrador | Recepcionista | Odontólogo |
|---|---|---|---|
| Inicio, Citas, Pacientes | ✔ | ✔ | ✔ |
| Pagos y botón "Cobrar" | ✔ | ✔ | — |
| Asistente IA | ✔ | — | ✔ |
| Mantenimiento | ✔ | — | — |

Los botones no permitidos se ocultan, y `AbrirFormulario` vuelve a revisar el permiso por si se llega
por otro camino.

## Auditoría (`IdUsuarioRegistro`)

Antes siempre quedaba en NULL. Ahora la Capa de Negocio pone `SesionUsuario.Actual.IdUsuario` al **registrar**
citas, pacientes, atenciones y filas del plan; el Asistente IA guarda su historial con el mismo usuario.
(Pagos es de otro integrante: no se tocó.)

## Cuentas iniciales

Una cuenta por rol (el Administrador ya ve todos los módulos, así que no tiene sentido darle dos roles a una persona):

| Rol | Usuario | Clave |
|---|---|---|
| Administrador | `Jesus` | `jesus123` |
| Recepcionista | `Yadhira` | `yadhira123` |
| Odontólogo | `Gustavo` | `gustavo123` |

Son datos **falsos, de prueba** (también están en el README): cámbienlos en Mantenimiento › Usuarios antes de usar
la base con datos reales o en Azure. La cuenta `admin` se eliminó del script.

La cuenta de Odontólogo está vinculada al odontólogo de ejemplo que crea el script ("Gustavo Por completar",
COP `SIN-COP-G`); completar sus datos en Mantenimiento.

## Qué tiene que hacer cada integrante

El script `BaseDatos/DentoTacnaDB.sql` se regeneró como **instalación limpia** (rama `sol-falta-los-pagos`):
la columna `IteracionesClave` ya está en `CREATE TABLE dbo.Usuario`, el rol 2 ya se llama "Recepcionista",
los procedimientos de acceso están en la sección 11 y las cuentas en la sección 12. No trae pasos de migración.

1. Borrar la base anterior y crearla vacía: `DROP DATABASE DentoTacnaDB; CREATE DATABASE DentoTacnaDB;`
   (los datos de prueba que tenían se pierden).
2. Seleccionarla y ejecutar el script completo (SSMS con F5, o `sqlcmd -I -f 65001 -d DentoTacnaDB -i DentoTacnaDB.sql`).
3. Ingresar eligiendo el rol, por ejemplo Administrador · `Jesus` / `jesus123`.

Sin la base nueva el login responde "Rol, usuario o contraseña incorrectos" (o que no se pudo conectar).

## Pruebas (01/12/2026, LocalDB, base temporal que luego se borró)

- Script completo en una base vacía y sección 12 ejecutada dos veces: sin errores.
- `clsAcceso_N.Validar` real: `admin`/`Admin123*` entra; `ADMIN` también; clave errónea y usuario inexistente se rechazan.
- `ListarUsuarios` con sesión de administrador lista las 4 cuentas; sin sesión lanza "no tiene permiso".
- Paciente y cita registrados con sesión: `IdUsuarioRegistro = 1` en las dos tablas.
- Base "antigua" (sin `IteracionesClave`, admin en SHA-256, rol "Recepción"): la sección 12 la migra y quedan las 4 cuentas con PBKDF2.
- Administración de cuentas (segunda base temporal): clave de 7 caracteres rechazada y de 8 aceptada; la cuenta nueva
  entra; nombre repetido, odontólogo sin vincular, desactivarse a sí mismo y quitarse el rol de Administrador se
  rechazan; editar con clave vacía conserva la clave; una cuenta desactivada no entra y al reactivarla vuelve a entrar;
  una Recepcionista no puede listar usuarios.
- `frmMantenimiento` creado de verdad (sin mostrarlo): la pestaña Usuarios cargó las 5 cuentas de la BD.
- Script regenerado como instalación limpia, ejecutado completo en una base vacía con `sqlcmd -b`: sin errores;
  crea 26 tablas, 6 vistas, 57 procedimientos, 1 función y las 4 cuentas. Con el código C# real: login de `admin`,
  clave errónea rechazada, lista de usuarios, indicadores del panel, catálogos, registro de un paciente (HC-00001)
  y de una cita.
- Login con combo Rol (base temporal con el script final, sin errores): cada cuenta entra **solo** con su rol
  (Jesus→Administrador, Yadhira→Recepcionista, Gustavo→Odontólogo; las otras 6 combinaciones se rechazan);
  la clave antigua de Jesús (`admin123`), una clave errónea y la cuenta `admin` eliminada se rechazan.
  `frmLogin` real cargó el combo con los 3 roles de la BD. Los 58 procedimientos del script se usan desde C#.
- No se probó haciendo clic dentro de la app (Ingresar, menú por rol, botones de la pestaña Usuarios).

## Pendientes

- [x] Pestaña Usuarios de Mantenimiento conectada a `clsAcceso_N`.
- [x] Contraseña de mínimo 8 caracteres al crear o cambiar una clave.
- [ ] Sacar la cadena de conexión del repositorio (archivo aparte ignorado por git).
- [x] Login con combo Rol y doble validación (rol + credenciales).
- [ ] Subir la base a Azure SQL y cambiar las claves de prueba.
- [ ] Probar el login y el menú por rol dentro de la app con las tres cuentas.
- [ ] Usar el odontólogo de la sesión en la anamnesis (`IdOdontologoAnamnesis`) cuando el rol sea Odontólogo.
