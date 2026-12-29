# OsmiozVentas

Plataforma de venta de entradas para eventos con cupo limitado y varios vendedores simultáneos.

| Carpeta | Contenido |
|---|---|
| `src/OsmiozVentas.Api` | ASP.NET Core Web API |
| `src/OsmiozVentas.Web` | Interfaz en Razor Pages, consume la API |
| `tests/OsmiozVentas.Tests` | Pruebas automatizadas |
| `database` | Scripts de tablas, stored procedure y datos de prueba |

Requiere el SDK de .NET 10 o superior. Para compilar:

```
dotnet build
```

## Base de datos

Con SQL Server LocalDB y `sqlcmd`, desde la raíz del repositorio:

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -i database/00_crear_base.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -d OsmiozVentas -i database/01_esquema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -d OsmiozVentas -i database/02_procedimientos.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -d OsmiozVentas -i database/03_datos_prueba.sql
```

Los scripts se pueden repetir sin perder datos. `-f 65001` conserva las tildes.

## API

La clave que firma los tokens no está en el repositorio. Configúrala una vez con un texto aleatorio de 32 caracteres o más:

```
dotnet user-secrets set "Jwt:Clave" "<texto aleatorio>" --project src/OsmiozVentas.Api
dotnet run --project src/OsmiozVentas.Api
```

Queda en `http://localhost:5100`. Si falta la clave, la API no arranca y muestra cómo configurarla.
Para usar otro SQL Server, cambia `ConnectionStrings:OsmiozVentas` con el mismo comando.

### Usuarios de prueba

| Usuario | Contraseña | Rol |
|---|---|---|
| `admin` | `Admin123!` | Admin |
| `vendedor1` | `Vendedor123!` | Vendedor |
| `vendedor2` | `Vendedor123!` | Vendedor |

### Obtener un token

`POST /api/auth/login` con este cuerpo:

```json
{ "nombreUsuario": "vendedor1", "password": "Vendedor123!" }
```

La respuesta incluye `token`, que se envía en las demás peticiones como `Authorization: Bearer <token>`.

## Interfaz web

Con la API en marcha, en otra terminal:

```
dotnet run --project src/OsmiozVentas.Web
```

Abre `http://localhost:5200` e inicia sesión con un usuario de prueba. Si la API usa otra dirección, cambia `Api:Url` en `appsettings.json` de la web.

## Pruebas

```
dotnet test
```

Las de la API usan SQL Server real: cada clase crea una base temporal con los scripts de `database` y la elimina al terminar.
Las de la web simulan la API.
Por defecto se usa LocalDB; para otro servidor, define `OSMIOZ_TEST_SQL` con su cadena de conexión.

En construcción: la guía completa se añade a medida que avanza el proyecto.
