-- Tablas de OsmiozVentas. Se puede ejecutar varias veces sin perder datos.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
CREATE TABLE dbo.Usuarios
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    NombreUsuario  NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Usuarios_NombreUsuario UNIQUE,
    NombreCompleto NVARCHAR(100)     NOT NULL,
    PasswordHash   NVARCHAR(200)     NOT NULL,
    Rol            VARCHAR(20)       NOT NULL CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Admin', 'Vendedor'))
);
GO

IF OBJECT_ID(N'dbo.Eventos', N'U') IS NULL
CREATE TABLE dbo.Eventos
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Eventos PRIMARY KEY,
    Nombre         NVARCHAR(150)     NOT NULL,
    FechaEvento    DATETIME2(0)      NOT NULL, -- UTC
    PrecioEntrada  DECIMAL(10,2)     NOT NULL CONSTRAINT CK_Eventos_Precio CHECK (PrecioEntrada >= 0),
    CapacidadTotal INT               NOT NULL CONSTRAINT CK_Eventos_Capacidad CHECK (CapacidadTotal BETWEEN 1 AND 1000000),
    Activo         BIT               NOT NULL CONSTRAINT DF_Eventos_Activo DEFAULT (1),
    INDEX IX_Eventos_FechaEvento (FechaEvento)
);
GO

IF OBJECT_ID(N'dbo.Ventas', N'U') IS NULL
CREATE TABLE dbo.Ventas
(
    Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Ventas PRIMARY KEY,
    EventoId       INT               NOT NULL CONSTRAINT FK_Ventas_Eventos REFERENCES dbo.Eventos (Id),
    VendedorId     INT               NOT NULL CONSTRAINT FK_Ventas_Vendedor REFERENCES dbo.Usuarios (Id),
    Cantidad       INT               NOT NULL CONSTRAINT CK_Ventas_Cantidad CHECK (Cantidad > 0),
    ImporteTotal   DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Ventas_Importe CHECK (ImporteTotal >= 0),
    FechaVenta     DATETIME2(3)      NOT NULL CONSTRAINT DF_Ventas_FechaVenta DEFAULT (SYSUTCDATETIME()),
    Estado         VARCHAR(20)       NOT NULL CONSTRAINT DF_Ventas_Estado DEFAULT ('Registrada')
                                              CONSTRAINT CK_Ventas_Estado CHECK (Estado IN ('Registrada', 'Anulada')),
    FechaAnulacion DATETIME2(3)      NULL,
    AnuladaPorId   INT               NULL CONSTRAINT FK_Ventas_AnuladaPor REFERENCES dbo.Usuarios (Id),
    -- Una venta anulada siempre dice cuándo y quién; una registrada, nunca.
    CONSTRAINT CK_Ventas_Anulacion CHECK
    (
        (Estado = 'Registrada' AND FechaAnulacion IS NULL AND AnuladaPorId IS NULL)
        OR (Estado = 'Anulada' AND FechaAnulacion IS NOT NULL AND AnuladaPorId IS NOT NULL)
    ),
    INDEX IX_Ventas_Evento_Estado (EventoId, Estado) INCLUDE (Cantidad),
    INDEX IX_Ventas_Vendedor (VendedorId, FechaVenta DESC)
);
GO
