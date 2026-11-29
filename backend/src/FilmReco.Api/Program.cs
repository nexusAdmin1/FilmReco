using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FilmReco.Api.Endpoints;
using FilmReco.Api.Errors;
using FilmReco.Api.Security;
using FilmReco.Application;
using FilmReco.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi();

// Les nombres restent des nombres en JSON (et dans le contrat OpenAPI / le client TypeScript généré).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

// Erreurs au format ProblemDetails (RFC 9457), sans stack trace.
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx => ctx.ProblemDetails.Extensions.Remove("exception"));
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();

// CORS : uniquement l'origine du front.
const string FrontendCorsPolicy = "frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
    policy.WithOrigins(allowedOrigins)
          .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
          .WithHeaders("Content-Type")));

// Rate limiting global, par adresse IP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue("RateLimiting:PermitPerMinute", 120),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));

    // Import : opération lourde, limitée à quelques envois par minute.
    options.AddFixedWindowLimiter(ImportEndpoints.RateLimitPolicy, limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
});

var app = builder.Build();

// SQLite, une seule instance : on applique les migrations au démarrage.
await app.Services.MigrateDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors(FrontendCorsPolicy);
app.UseRateLimiter();

app.MapHealthEndpoints();
app.MapImportEndpoints();
app.MapLibraryEndpoints();
app.MapFilmEndpoints();
app.MapProfileEndpoints();
app.MapDiscoveryEndpoints();
app.MapQuizEndpoints();
app.MapMyListEndpoints();
app.MapExploreEndpoints();

await app.RunAsync();

/// <summary>Point d'entrée exposé pour WebApplicationFactory dans les tests.</summary>
public partial class Program;
