-- Datos de prueba. Se puede ejecutar varias veces: solo inserta lo que falta.
-- Claves, solo para desarrollo: admin / Admin123!   vendedor1 y vendedor2 / Vendedor123!
-- Se guardan como hash PBKDF2 (PasswordHasher de ASP.NET Core Identity).
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

INSERT INTO dbo.Usuarios (NombreUsuario, NombreCompleto, PasswordHash, Rol)
SELECT d.NombreUsuario, d.NombreCompleto, d.PasswordHash, d.Rol
FROM (VALUES
    (N'admin',     N'Ana Administradora', N'AQAAAAIAAYagAAAAED6rGtAo4VtwGWgMJ4QDhAyYbIJ7CdwwQ3/slszjukEjz7v2b57/wBVRssQUmFVxzQ==', 'Admin'),
    (N'vendedor1', N'Víctor Vendedor',    N'AQAAAAIAAYagAAAAEI2lD3cMCDonKhUp2URGkSAHKmuFaf/B0b9INXcpo0Wd2GYzAT1ZnzBVkR/pMKqClA==', 'Vendedor'),
    (N'vendedor2', N'Valeria Ventas',     N'AQAAAAIAAYagAAAAENWZpLkeX8F73VPFoArlKQy/Px4SNX30Go14RlQSfymFP8Wee4b2w9AgtreHw57Gcg==', 'Vendedor')
) AS d (NombreUsuario, NombreCompleto, PasswordHash, Rol)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Usuarios u WHERE u.NombreUsuario = d.NombreUsuario);

-- Fechas relativas al día de carga para que los casos no caduquen. 01:00 UTC = 20:00 en Lima.
DECLARE @Base DATETIME2(0) = DATEADD(HOUR, 1, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2(0)));

INSERT INTO dbo.Eventos (Nombre, FechaEvento, PrecioEntrada, CapacidadTotal, Activo)
SELECT d.Nombre, d.FechaEvento, d.PrecioEntrada, d.CapacidadTotal, d.Activo
FROM (VALUES
    (N'Concierto de Verano',      DATEADD(DAY, 60, @Base),  80.00,   5, 1), -- activo, cupo de 5
    (N'Festival de Jazz',         DATEADD(DAY, 90, @Base), 120.00, 200, 0), -- inactivo
    (N'Noche de Teatro Clásico',  DATEADD(DAY, -30, @Base), 45.50, 100, 1)  -- fecha ya pasada
) AS d (Nombre, FechaEvento, PrecioEntrada, CapacidadTotal, Activo)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Eventos e WHERE e.Nombre = d.Nombre);
GO
