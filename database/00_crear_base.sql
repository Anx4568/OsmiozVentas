-- Crea la base de datos si no existe. Ejecutar conectado a master.
IF DB_ID(N'OsmiozVentas') IS NULL
    CREATE DATABASE OsmiozVentas;
GO
