# Sistema-Clinico-DentoTacna
Sistema de gestión para la Clínica Dental DentoTacna, desarrollado en C# Windows Forms y SQL Server.

## Base de datos

El script está en `PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA/BaseDatos/DentoTacnaDB.sql` y es de **instalación limpia**:

1. Crear una base vacía (`CREATE DATABASE DentoTacnaDB;`) y seleccionarla. En Azure SQL, crearla desde el portal y conectarse a ella.
2. Ejecutar el script completo (SSMS con F5, o `sqlcmd -I -f 65001 -d DentoTacnaDB -i DentoTacnaDB.sql`).
3. Si ya tenían una `DentoTacnaDB` de una versión anterior, bórrenla y créenla de nuevo antes de ejecutarlo.

## Cuentas de prueba

> ⚠️ **Datos falsos, solo para desarrollo y pruebas.** Cambien estas claves (Mantenimiento › Usuarios)
> antes de usar la base con datos reales o publicarla en Azure.

| Usuario | Nombre | Rol | Clave |
|---|---|---|---|
| `admin` | Administrador del sistema | Administrador | `Admin123*` |
| `Jesus` | Jesús | Administrador | `admin123` |
| `Yadhira` | Yadhira | Administrador | `yadhira123` |
| `Gustavo` | Gustavo | Administrador | `gustavo123` |

El nombre de usuario no distingue mayúsculas (`gustavo` también entra); la clave sí.

### Cómo se guardan las claves

| Dato | Valor |
|---|---|
| Algoritmo | PBKDF2-HMAC-SHA256 (`Rfc2898DeriveBytes` de .NET) |
| Iteraciones | 600 000 (columna `Usuario.IteracionesClave`; se aceptan de 600 000 a 2 000 000) |
| Sal | 16 bytes aleatorios, distinta para cada cuenta (`Usuario.Sal`) |
| Hash | 32 bytes (`Usuario.ClaveHash`) |
| Dónde se calcula | `CapaNegocio/clsAcceso_N.cs`. La base nunca recibe ni guarda la clave en texto |
| Comparación | En tiempo constante (no revela cuántos bytes coinciden) |
| Largo de la clave | Mínimo 8 caracteres al crear una cuenta o cambiar su clave; máximo 256 |
| Cuenta sin `IteracionesClave` | No puede ingresar hasta que un administrador le asigne una clave nueva |

### Permisos por rol

| Módulo | Administrador | Recepcionista | Odontólogo |
|---|---|---|---|
| Inicio, Citas, Pacientes | ✔ | ✔ | ✔ |
| Pagos y "Cobrar" | ✔ | ✔ | — |
| Asistente IA | ✔ | — | ✔ |
| Mantenimiento (odontólogos, tratamientos, usuarios) | ✔ | — | — |

Las cuentas de prueba son todas de Administrador. Para probar los otros roles, creen una cuenta de
Recepcionista o de Odontólogo en Mantenimiento › Usuarios (la de Odontólogo necesita un odontólogo activo vinculado).

Más detalle en `PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA/Docs/LOGIN_ROLES.md`.
