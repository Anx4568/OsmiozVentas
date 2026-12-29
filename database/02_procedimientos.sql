SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/*
  Registra una venta controlando el cupo del evento.

  @Resultado:
    0 = venta registrada     3 = el evento ya pasó
    1 = el evento no existe  4 = no hay cupo suficiente
    2 = evento inactivo      5 = cantidad inválida

  UPDLOCK bloquea la fila del evento hasta el final de la transacción: dos ventas
  simultáneas del mismo evento se atienden de una en una, así que la segunda ya ve
  el cupo que dejó la primera. Las ventas de otros eventos no esperan.
*/
CREATE OR ALTER PROCEDURE dbo.usp_RegistrarVenta
    @EventoId    INT,
    @VendedorId  INT,
    @Cantidad    INT,
    @Resultado   INT OUTPUT,
    @VentaId     INT OUTPUT,
    @Disponibles INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT @Resultado = NULL, @VentaId = NULL, @Disponibles = NULL;

    IF @Cantidad IS NULL OR @Cantidad <= 0
    BEGIN
        SET @Resultado = 5;
        RETURN;
    END;

    DECLARE @Precio DECIMAL(10,2), @Capacidad INT, @Activo BIT, @FechaEvento DATETIME2(0);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @Precio = PrecioEntrada,
               @Capacidad = CapacidadTotal,
               @Activo = Activo,
               @FechaEvento = FechaEvento
        FROM dbo.Eventos WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @EventoId;

        IF @Capacidad IS NULL
            SET @Resultado = 1;
        ELSE
        BEGIN
            -- Solo cuentan las registradas: al anular una venta, su cupo queda libre.
            SELECT @Disponibles = @Capacidad - ISNULL(SUM(Cantidad), 0)
            FROM dbo.Ventas
            WHERE EventoId = @EventoId AND Estado = 'Registrada';

            SET @Resultado = CASE
                WHEN @Activo = 0 THEN 2
                WHEN @FechaEvento <= SYSUTCDATETIME() THEN 3
                WHEN @Cantidad > @Disponibles THEN 4
                ELSE 0
            END;
        END;

        IF @Resultado = 0
        BEGIN
            INSERT INTO dbo.Ventas (EventoId, VendedorId, Cantidad, ImporteTotal)
            VALUES (@EventoId, @VendedorId, @Cantidad, @Precio * @Cantidad);

            SET @VentaId = SCOPE_IDENTITY();
            SET @Disponibles = @Disponibles - @Cantidad;
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
