using System.Globalization;

namespace OsmiozVentas.Web;

/// <summary>La API trabaja en UTC; todo lo que ve el usuario se muestra en hora de Lima y en soles.</summary>
public static class Formato
{
    private static readonly CultureInfo Peru = CultureInfo.GetCultureInfo("es-PE");
    private static readonly TimeZoneInfo Lima = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");

    public static DateTime EnLima(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Lima);

    public static DateTime DesdeLima(DateTime lima) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(lima, DateTimeKind.Unspecified), Lima);

    public static string Fecha(DateTime utc) => EnLima(utc).ToString("d MMM yyyy", Peru);

    /// <summary>Por ejemplo: "Martes 26 de enero de 2027, 19:00".</summary>
    public static string FechaLarga(DateTime utc)
    {
        var texto = EnLima(utc).ToString("dddd d 'de' MMMM 'de' yyyy, HH:mm", Peru);
        return char.ToUpper(texto[0], Peru) + texto[1..];
    }

    public static string Hora(DateTime utc) => EnLima(utc).ToString("HH:mm", Peru);

    public static string Soles(decimal importe) => "S/ " + importe.ToString("N2", Peru);

    public static string Numero(int numero) => numero.ToString("N0", Peru);

    public static string Serie(int id) => "N.º " + id.ToString("D5");

    public static string Entradas(int cantidad) => cantidad == 1 ? "1 entrada" : $"{cantidad} entradas";
}
