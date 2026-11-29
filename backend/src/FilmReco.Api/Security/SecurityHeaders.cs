namespace FilmReco.Api.Security;

internal static class SecurityHeaders
{
    /// <summary>En-têtes de sécurité de base, posés sur toutes les réponses de l'API.</summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Cross-Origin-Resource-Policy"] = "same-site";
            await next(context);
        });
}
