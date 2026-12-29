# OsmiozVentas

Plataforma para vender entradas de eventos con cupo limitado, pensada para varios vendedores que operan a la vez.
El Admin gestiona los eventos y anula ventas; el Vendedor consulta eventos, vende y ve sus propias ventas.

**Incluye el MVP y los cinco bonus del reto:** gestión de eventos, filtros con paginación en la base de datos,
interfaz responsive, Swagger, y manejo centralizado de errores con logs.

| Carpeta | Contenido |
|---|---|
| `src/OsmiozVentas.Api` | ASP.NET Core Web API con EF Core |
| `src/OsmiozVentas.Web` | Interfaz en Razor Pages; solo se comunica con la API |
| `tests/OsmiozVentas.Tests` | Pruebas automatizadas (xUnit) |
| `database` | Scripts de tablas, stored procedure y datos de prueba |

## Requisitos previos

- [SDK de .NET 10](https://dotnet.microsoft.com/download) o superior.
- SQL Server 2019 o superior. Los comandos usan LocalDB, que se instala con Visual Studio o SQL Server Express.
- `sqlcmd`. También puedes ejecutar los scripts desde SQL Server Management Studio, en el mismo orden.

## Levantar el proyecto desde cero

Todos los comandos se ejecutan desde la raíz del repositorio.

### 1. Clonar

```
git clone https://github.com/Anx4568/OsmiozVentas.git
cd OsmiozVentas
```

### 2. Crear la base de datos

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -i database/00_crear_base.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -d OsmiozVentas -i database/01_esquema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -d OsmiozVentas -i database/02_procedimientos.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001 -d OsmiozVentas -i database/03_datos_prueba.sql
```

Se pueden repetir sin perder datos. `-f 65001` conserva las tildes.

### 3. Configurar la clave de los tokens

No está en el repositorio porque es un secreto. Usa un texto aleatorio de 32 caracteres o más:

```
dotnet user-secrets set "Jwt:Clave" "<texto aleatorio>" --project src/OsmiozVentas.Api
```

Si falta, la API no arranca y muestra este mismo comando.

**Si no usas LocalDB**, cambia `-S` en el paso anterior e indica tu conexión:

```
dotnet user-secrets set "ConnectionStrings:OsmiozVentas" "<cadena de conexión>" --project src/OsmiozVentas.Api
```

### 4. Arrancar la API y la web

En dos terminales:

```
dotnet run --project src/OsmiozVentas.Api
```

```
dotnet run --project src/OsmiozVentas.Web
```

| Dirección | Qué es |
|---|---|
| `http://localhost:5200` | Interfaz web |
| `http://localhost:5100/swagger` | Documentación interactiva de la API |

Si la API usa otra dirección, cambia `Api:Url` en `src/OsmiozVentas.Web/appsettings.json`.

## Usuarios de prueba

| Usuario | Contraseña | Rol |
|---|---|---|
| `admin` | `Admin123!` | Admin |
| `vendedor1` | `Vendedor123!` | Vendedor |
| `vendedor2` | `Vendedor123!` | Vendedor |

También se cargan tres eventos: uno activo con cupo de 5, uno inactivo y uno con fecha pasada.

## Obtener un token

`POST http://localhost:5100/api/auth/login` con este cuerpo:

```json
{ "nombreUsuario": "vendedor1", "password": "Vendedor123!" }
```

La respuesta incluye `token`, válido durante 8 horas. Envíalo en las demás peticiones:

```
Authorization: Bearer <token>
```

En Swagger, ejecuta el login, copia el `token` y pégalo en **Authorize**, sin la palabra `Bearer`.

## Endpoints y códigos HTTP

| Endpoint | Rol | Éxito | Errores propios |
|---|---|---|---|
| `POST /api/auth/login` | Público | 200 | 400, 401 |
| `GET /api/eventos` | Ambos | 200 | 400 |
| `GET /api/eventos/{id}` | Ambos | 200 | 404 |
| `POST /api/eventos` | Admin | 201 | 400 |
| `PUT /api/eventos/{id}` | Admin | 200 | 400, 404, 409 |
| `PATCH /api/eventos/{id}/estado` | Admin | 204 | 400, 404 |
| `POST /api/ventas` | Vendedor | 201 | 400, 404, 409 |
| `GET /api/ventas` | Ambos | 200 | |
| `GET /api/ventas/{id}` | Ambos | 200 | 404 |
| `POST /api/ventas/{id}/anulacion` | Admin | 200 | 404, 409 |

`GET /api/eventos` acepta `nombre`, `desde` (incluido), `hasta` (excluido), `pagina` y `tamano` (máximo 50). Las fechas son UTC.

### Por qué cada código

| Código | Motivo |
|---|---|
| 200 OK | La operación terminó y la respuesta trae datos útiles, como la venta ya anulada. |
| 201 Created | Se creó un recurso. La cabecera `Location` indica dónde consultarlo. |
| 204 No Content | El estado cambió y no hay nada más que devolver. |
| 400 Bad Request | Los datos son inválidos por sí mismos, como una cantidad de 0. Hay que corregir la petición. |
| 401 Unauthorized | Falta el token, caducó o las credenciales no son correctas. |
| 403 Forbidden | El usuario está identificado, pero su rol no permite la operación. |
| 404 Not Found | El recurso no existe. También se usa para una venta de otro vendedor, para no revelar que existe. |
| 409 Conflict | La petición es válida, pero choca con el estado actual: sin cupo, evento inactivo o pasado, venta ya anulada. La misma petición podría funcionar en otro momento. |
| 500 Internal Server Error | Fallo no previsto. El detalle queda en el log y la respuesta trae un `traceId` para localizarlo. |

**Verbos:** `PUT` reemplaza los datos editables del evento y `PATCH` cambia solo su estado. La anulación usa `POST` y no
`DELETE` porque la venta no se elimina: cambia de estado y se puede seguir consultando.

## Cómo se llama al stored procedure desde .NET

`dbo.usp_RegistrarVenta` se ejecuta con ADO.NET sobre la conexión de EF Core, como `StoredProcedure` y con parámetros tipados.
No se construye ninguna cadena SQL. Extracto de
[`VentaService.cs`](src/OsmiozVentas.Api/Services/VentaService.cs):

```csharp
comando.CommandText = "dbo.usp_RegistrarVenta";
comando.CommandType = CommandType.StoredProcedure;
comando.Parameters.Add("@EventoId", SqlDbType.Int).Value = request.EventoId;
comando.Parameters.Add("@VendedorId", SqlDbType.Int).Value = vendedorId; // sale del token
comando.Parameters.Add("@Cantidad", SqlDbType.Int).Value = request.Cantidad;
// @Resultado, @VentaId y @Disponibles son parámetros de salida
await comando.ExecuteNonQueryAsync(ct);
```

El procedimiento devuelve en `@Resultado` un código (registrada, evento inexistente, inactivo, pasado, sin cupo o cantidad
inválida) que la API traduce al código HTTP y al mensaje correspondientes.

## Decisiones

- **Control de cupo en la base de datos.** El procedimiento bloquea la fila del evento con `UPDLOCK` mientras comprueba el cupo
  y registra la venta. Dos ventas simultáneas del mismo evento se atienden de una en una; las de otros eventos no esperan.
- **El cupo se calcula, no se guarda.** Disponibles = capacidad − entradas de ventas registradas. Al anular, las entradas vuelven
  solas y no hay un contador que pueda desajustarse.
- **Anulación en un único `UPDATE`** condicionado a que la venta siga registrada: solo puede tener éxito una vez.
- **Editar un evento usa el mismo bloqueo**, para que la capacidad no quede por debajo de lo vendido si entra una venta a la vez.
- **El cliente no decide importe ni vendedor.** Esos campos no existen en el DTO: si se envían, se ignoran.
- **Los eventos se desactivan, no se borran**, porque sus ventas los necesitan.
- **Scripts SQL en lugar de migraciones**, para que las tablas y el procedimiento se lean y ejecuten igual en cualquier servidor.
- **API y web separadas.** La web guarda el token en una cookie cifrada y `HttpOnly`, fuera del alcance de JavaScript.
- **Fechas en UTC** en la base y la API; la web las muestra en hora de Lima.

Lo que el enunciado no precisaba y se resolvió así: el Admin no vende, se puede anular una venta aunque el evento haya pasado, y
el vendedor ve los eventos inactivos y pasados, pero no puede venderlos.

## Pruebas

```
dotnet test
```

Las de la API usan SQL Server real: cada clase crea una base temporal con los scripts de `database` y la elimina al terminar.
Las de la web simulan la API. Por defecto se usa LocalDB; para otro servidor, define la variable de entorno `OSMIOZ_TEST_SQL`
con su cadena de conexión.

La más representativa lanza 20 ventas simultáneas sobre un cupo de 5 y comprueba que se registran exactamente 5.

## Pendiente

- Paginar el listado de ventas; hoy se devuelve completo.
- Limitar los intentos de inicio de sesión.
- HTTPS en los perfiles de desarrollo y despliegue.
- Gestión de usuarios desde la interfaz; hoy se cargan por script.
- Revisar la interfaz en Firefox y Safari, con lectores de pantalla y la impresión del ticket en papel.
