using FilmReco.Application.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace FilmReco.Api.Errors;

/// <summary>Traduit les exceptions métier en réponses ProblemDetails (400 / 404). Les autres restent des 500 génériques.</summary>
internal sealed class ApplicationExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            InvalidInputException => (StatusCodes.Status400BadRequest, "Requête invalide"),
            NotFoundException => (StatusCodes.Status404NotFound, "Introuvable"),
            _ => (0, null),
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message },
        });
    }
}
