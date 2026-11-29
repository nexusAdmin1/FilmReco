using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FilmReco.Api.Endpoints;

/// <summary>
/// Lecture d'un export ZIP envoyé brut dans le corps de la requête (pas de multipart) : plus simple à valider et à limiter.
/// Le fichier est copié en mémoire avec une taille maximale, jamais écrit sur le disque.
/// </summary>
internal static class ZipUpload
{
    private static readonly string[] AcceptedContentTypes = ["application/zip", "application/x-zip-compressed", "application/octet-stream"];

    /// <returns>Le ZIP en mémoire (à libérer par l'appelant), ou un problème à renvoyer tel quel.</returns>
    public static async Task<(MemoryStream? Archive, ProblemHttpResult? Problem)> ReadAsync(HttpRequest request, long maxBytes, CancellationToken ct)
    {
        var mediaType = request.ContentType?.Split(';')[0].Trim();
        if (mediaType is null || !AcceptedContentTypes.Contains(mediaType, StringComparer.OrdinalIgnoreCase))
        {
            return (null, TypedResults.Problem(
                statusCode: StatusCodes.Status415UnsupportedMediaType,
                title: "Type de fichier non pris en charge",
                detail: "Envoyez le fichier ZIP exporté depuis Letterboxd."));
        }

        if (request.ContentLength > maxBytes)
        {
            return (null, TooLarge(maxBytes));
        }

        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } sizeFeature)
        {
            sizeFeature.MaxRequestBodySize = maxBytes;
        }

        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                await buffer.DisposeAsync();
                return (null, TooLarge(maxBytes));
            }

            buffer.Write(chunk, 0, read);
        }

        if (buffer.Length == 0)
        {
            await buffer.DisposeAsync();
            return (null, TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Requête invalide", detail: "Le fichier est vide."));
        }

        buffer.Position = 0;
        return (buffer, null);
    }

    private static ProblemHttpResult TooLarge(long maxBytes) => TypedResults.Problem(
        statusCode: StatusCodes.Status413PayloadTooLarge,
        title: "Fichier trop volumineux",
        detail: $"Le ZIP ne doit pas dépasser {maxBytes / (1024 * 1024)} Mo.");
}
