using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace FilmReco.Infrastructure.Tmdb;

/// <summary>Ajoute l'authentification TMDB à chaque requête : en-tête Bearer (jeton v4) ou paramètre api_key (clé v3).</summary>
internal sealed class TmdbAuthHandler(IOptions<TmdbOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var key = options.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Clé TMDB manquante. En dev : dotnet user-secrets set \"Tmdb:ApiKey\" \"<clé>\" --project src/FilmReco.Api");
        }

        if (key.StartsWith("eyJ", StringComparison.Ordinal))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }
        else if (request.RequestUri is { } uri)
        {
            var separator = string.IsNullOrEmpty(uri.Query) ? "?" : "&";
            request.RequestUri = new Uri($"{uri}{separator}api_key={Uri.EscapeDataString(key)}");
        }

        return base.SendAsync(request, cancellationToken);
    }
}
