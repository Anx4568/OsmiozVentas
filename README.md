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

En construcción: la guía completa se añade a medida que avanza el proyecto.
