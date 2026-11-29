using FilmReco.Api.Tests.Fakes;
using FilmReco.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FilmReco.Api.Tests;

/// <summary>
/// Lance l'API en mémoire avec une base SQLite temporaire (un fichier par instance) et un faux catalogue TMDB.
/// </summary>
public sealed class FilmRecoApiFactory : WebApplicationFactory<Program>
{
    public const string FrontendOrigin = "http://localhost:5173";

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"filmreco-tests-{Guid.NewGuid():N}.db");

    /// <summary>
    /// Films vus dans l'export de test : Heat (4,5), Spirited Away (5), Dune 1984 ; Parasite en watchlist.
    /// Les autres films ne servent qu'aux recherches et suggestions.
    /// </summary>
    public FakeFilmCatalog Catalog { get; } = new FakeFilmCatalog()
        .Add(949, "Heat", 1995, ["Crime", "Thriller"], "Michael Mann")
        .Add(129, "Spirited Away", 2001, ["Animation"], "Hayao Miyazaki", "JP")
        .Add(438631, "Dune", 2021, ["Science Fiction"])
        .Add(841, "Dune", 1984, ["Science Fiction"])
        .Add(496243, "Parasite", 2019, ["Thriller"], "Bong Joon-ho", "KR")
        .Add(1001, "Collateral", 2004, ["Crime", "Thriller"], "Michael Mann")
        .Add(1002, "Thief", 1981, ["Crime"], "Michael Mann")
        .Add(1003, "Princess Mononoke", 1997, ["Animation"], "Hayao Miyazaki", "JP")
        .Add(1004, "Some Comedy", 2010, ["Comedy"], vote: 5.5)
        .Add(1005, "Scary Night", 2015, ["Horror"], runtime: 92)
        .Add(1006, "Family Trip", 2012, ["Animation", "Family", "Adventure"], runtime: 95)
        .Add(1007, "Long Epic Comedy", 2018, ["Comedy"], runtime: 170)
        .Recommend(949, 1001, 1002, 1004)
        .Recommend(129, 1003)
        .Stream(1001, 8)
        .Stream(1004, 119, 381);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:FilmReco", $"Data Source={_databasePath};Pooling=False");
        builder.UseSetting("Cors:AllowedOrigins:0", FrontendOrigin);
        builder.UseSetting("RateLimiting:PermitPerMinute", "10000");
        builder.UseSetting("Tmdb:ApiKey", "test-key");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IFilmCatalog>();
            services.AddSingleton<IFilmCatalog>(Catalog);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
            // fichier temporaire : tant pis s'il reste
        }
    }
}
