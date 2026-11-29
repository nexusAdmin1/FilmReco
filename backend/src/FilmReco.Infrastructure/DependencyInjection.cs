using FilmReco.Application.Abstractions;
using FilmReco.Infrastructure.Identity;
using FilmReco.Infrastructure.Letterboxd;
using FilmReco.Infrastructure.Matching;
using FilmReco.Infrastructure.Persistence;
using FilmReco.Infrastructure.Tmdb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FilmReco.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FilmReco")
            ?? throw new InvalidOperationException("ConnectionStrings:FilmReco est manquante.");

        services.AddDbContext<FilmRecoDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IFilmRecoDb>(sp => sp.GetRequiredService<FilmRecoDbContext>());

        services.AddSingleton(TimeProvider.System);
        services.AddMemoryCache();
        services.AddSingleton<ICurrentUser, FixedCurrentUser>();

        // Letterboxd
        services.AddOptions<LetterboxdImportOptions>().Bind(configuration.GetSection(LetterboxdImportOptions.SectionName));
        services.AddSingleton<ILetterboxdSource, ZipLetterboxdSource>();

        // TMDB : client HTTP typé, authentification et résilience (retries, gestion du 429, timeouts).
        services.AddOptions<TmdbOptions>()
            .Bind(configuration.GetSection(TmdbOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                "Clé TMDB manquante. En dev : dotnet user-secrets set \"Tmdb:ApiKey\" \"<clé>\" --project src/FilmReco.Api ; en prod : variable Tmdb__ApiKey.")
            .ValidateOnStart();
        services.AddTransient<TmdbAuthHandler>();
        services.AddHttpClient<IFilmCatalog, TmdbFilmCatalog>((sp, client) =>
            {
                client.BaseAddress = sp.GetRequiredService<IOptions<TmdbOptions>>().Value.BaseUrl;
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
            })
            .AddHttpMessageHandler<TmdbAuthHandler>()
            .AddStandardResilienceHandler();

        // Rapprochement TMDB en tâche de fond
        services.AddSingleton<ChannelMatchingQueue>();
        services.AddSingleton<IMatchingQueue>(sp => sp.GetRequiredService<ChannelMatchingQueue>());
        services.AddHostedService<MatchingBackgroundService>();

        return services;
    }

    /// <summary>Applique les migrations EF Core en attente (SQLite, application mono-instance).</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FilmRecoDbContext>();
        await db.Database.MigrateAsync();
    }
}
