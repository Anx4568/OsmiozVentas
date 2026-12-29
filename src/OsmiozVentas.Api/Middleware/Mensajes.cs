using Microsoft.AspNetCore.WebUtilities;

namespace OsmiozVentas.Api.Middleware;

/// <summary>Pone en español los títulos que ASP.NET Core genera por su cuenta.</summary>
public static class Mensajes
{
    public static void Traducir(ProblemDetailsContext contexto)
    {
        var problema = contexto.ProblemDetails;
        if (problema is HttpValidationProblemDetails)
        {
            problema.Title = "Revisa los datos enviados.";
            return;
        }

        // Un título propio, como "El evento no existe.", se respeta.
        if (problema.Status is not { } codigo || problema.Title != ReasonPhrases.GetReasonPhrase(codigo))
            return;

        problema.Title = codigo switch
        {
            StatusCodes.Status401Unauthorized => "Necesitas un token válido para continuar.",
            StatusCodes.Status403Forbidden => "Tu rol no permite esta operación.",
            StatusCodes.Status404NotFound => "La ruta no existe.",
            _ => problema.Title
        };
    }
}
