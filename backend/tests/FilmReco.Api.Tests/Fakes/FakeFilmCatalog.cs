using System.Collections.Concurrent;
using FilmReco.Application.Abstractions;
using FilmReco.Domain.Films;

namespace FilmReco.Api.Tests.Fakes;

/// <summary>Catalogue TMDB en mémoire pour les tests (aucun appel réseau).</summary>
public sealed class FakeFilmCatalog : IFilmCatalog
{
    private readonly ConcurrentDictionary<int, (Film Film, double Vote)> _films = new();
    private readonly ConcurrentDictionary<int, int[]> _recommendations = new();
    private readonly List<string> _genreNames = [];
    private readonly ConcurrentDictionary<int, int[]> _streaming = new();
    private readonly ConcurrentDictionary<int, DateOnly> _releases = new();
    private readonly ConcurrentDictionary<int, List<ReleaseDate>> _releaseDates = new();
    private readonly ConcurrentDictionary<int, (string Name, string Department, (int FilmId, bool AsDirector)[] Credits)> _people = new();

    public static readonly IReadOnlyList<WatchProvider> Providers =
        [new(8, "Netflix", "/netflix.png"), new(119, "Amazon Prime Video", "/prime.png"), new(381, "Canal+", "/canal.png")];

    /// <summary>Identifiants TMDB réels pour les genres connus (le questionnaire s'appuie dessus).</summary>
    private static readonly Dictionary<string, int> KnownGenreIds = new(StringComparer.Ordinal)
    {
        ["Action"] = 28, ["Adventure"] = 12, ["Animation"] = 16, ["Comedy"] = 35, ["Crime"] = 80,
        ["Drama"] = 18, ["Family"] = 10751, ["Horror"] = 27, ["Romance"] = 10749,
        ["Science Fiction"] = 878, ["Thriller"] = 53,
    };

    public FakeFilmCatalog Add(int id, string title, int year, string[] genres, string director = "", string country = "US", double vote = 7.5, int runtime = 120)
    {
        foreach (var g in genres.Where(g => !_genreNames.Contains(g)))
        {
            _genreNames.Add(g);
        }

        var film = new Film(new TmdbId(id), title, title, year, runtime, $"/{id}.jpg", genres,
            [string.IsNullOrEmpty(director) ? "Director " + id : director], [country], DateTimeOffset.UnixEpoch, $"Synopsis de {title}");
        _films[id] = (film, vote);
        return this;
    }

    public FakeFilmCatalog Recommend(int seedId, params int[] ids)
    {
        _recommendations[seedId] = ids;
        return this;
    }

    /// <summary>Le film est inclus dans l'abonnement de ces plateformes.</summary>
    public FakeFilmCatalog Stream(int id, params int[] providerIds)
    {
        _streaming[id] = providerIds;
        return this;
    }

    /// <summary>Date de sortie (utilisée par les filtres « sorti entre … et … »).</summary>
    public FakeFilmCatalog Released(int id, DateOnly date)
    {
        _releases[id] = date;
        return this;
    }

    /// <summary>Sortie d'un type donné dans un pays (« FR » = pays configuré).</summary>
    public FakeFilmCatalog ReleaseOn(int id, ReleaseType type, DateOnly date, string country = "FR")
    {
        _releaseDates.GetOrAdd(id, _ => []).Add(new ReleaseDate(type, date, country, country == "FR"));
        return this;
    }

    /// <summary>Déclare une personne et sa filmographie.</summary>
    public FakeFilmCatalog Person(int id, string name, string department, params (int FilmId, bool AsDirector)[] credits)
    {
        _people[id] = (name, department, credits);
        return this;
    }

    public int GenreId(string name) => KnownGenreIds.TryGetValue(name, out var id) ? id : 1000 + _genreNames.IndexOf(name);

    public Task<IReadOnlyList<FilmCandidate>> SearchAsync(string query, int? year, CancellationToken cancellationToken)
    {
        IReadOnlyList<FilmCandidate> results = [.. _films.Values
            .Select(x => x.Film)
            .Where(f => FilmMatcher.Normalize(f.Title).Contains(FilmMatcher.Normalize(query), StringComparison.Ordinal))
            .Where(f => year is null || f.Year == year)
            .Select(f => new FilmCandidate(f.Id, f.Title, f.OriginalTitle, f.Year, 10, f.PosterPath))];
        return Task.FromResult(results);
    }

    public Task<Film?> GetDetailsAsync(TmdbId id, CancellationToken cancellationToken) =>
        Task.FromResult(_films.TryGetValue(id.Value, out var x) ? x.Film : null);

    public Task<IReadOnlyList<CatalogGenre>> GetGenresAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CatalogGenre>>([.. _genreNames.Select(n => new CatalogGenre(GenreId(n), n))]);

    public Task<IReadOnlyList<CatalogFilm>> DiscoverAsync(DiscoverQuery query, int page, CancellationToken cancellationToken)
    {
        if (page > 1)
        {
            return Task.FromResult<IReadOnlyList<CatalogFilm>>([]);
        }

        var genre = query.GenreId is { } id ? _genreNames.FirstOrDefault(n => GenreId(n) == id) ?? "?" : null;
        IReadOnlyList<CatalogFilm> results = [.. _films.Values
            .Where(x => genre is null || x.Film.Genres.Contains(genre))
            .Where(x => query.FromYear is null || x.Film.Year >= query.FromYear)
            .Where(x => query.ToYear is null || x.Film.Year <= query.ToYear)
            .Where(x => query.OriginCountry is null || x.Film.Countries.Contains(query.OriginCountry))
            .Where(x => query.MaxRuntime is null || x.Film.RuntimeMinutes <= query.MaxRuntime)
            .Where(x => query.ReleaseTypes is not null || query.ReleasedFrom is null || (_releases.TryGetValue(x.Film.Id.Value, out var d) && d >= query.ReleasedFrom))
            .Where(x => query.ReleaseTypes is not null || query.ReleasedTo is null || (_releases.TryGetValue(x.Film.Id.Value, out var d) && d <= query.ReleasedTo))
            .Where(x => query.ReleaseTypes is null || (_releaseDates.TryGetValue(x.Film.Id.Value, out var dates) && dates.Any(r =>
                query.ReleaseTypes.Contains(r.Type)
                && (!query.ReleaseInMyRegionOnly || r.InMyRegion)
                && (query.ReleasedFrom is null || r.Date >= query.ReleasedFrom)
                && (query.ReleasedTo is null || r.Date <= query.ReleasedTo))))
            .Select(x => ToCatalog(x.Film, x.Vote))];
        return Task.FromResult(results);
    }

    public Task<IReadOnlyList<CatalogFilm>> GetRecommendationsAsync(TmdbId id, CancellationToken cancellationToken)
    {
        IReadOnlyList<CatalogFilm> results = _recommendations.TryGetValue(id.Value, out var ids)
            ? [.. ids.Select(i => _films[i]).Select(x => ToCatalog(x.Film, x.Vote))]
            : [];
        return Task.FromResult(results);
    }

    public Task<FilmExtras?> GetExtrasAsync(TmdbId id, CancellationToken cancellationToken) =>
        Task.FromResult(_films.TryGetValue(id.Value, out var x)
            ? new FilmExtras("Une accroche", $"/backdrop{id.Value}.jpg", x.Vote, 1000, [new CastMember(id.Value * 10, "Acteur " + id.Value, "Rôle", null)], "abc123",
                [.. _people.Where(p => p.Value.Credits.Any(c => c.FilmId == id.Value && c.AsDirector)).Select(p => new PersonRef(p.Key, p.Value.Name))])
            : null);

    public Task<WatchAvailability> GetWatchProvidersAsync(TmdbId id, CancellationToken cancellationToken) =>
        Task.FromResult(_streaming.TryGetValue(id.Value, out var ids)
            ? new WatchAvailability("https://www.themoviedb.org/movie/" + id.Value + "/watch", [.. Providers.Where(p => ids.Contains(p.Id))], [], [])
            : WatchAvailability.None);

    public Task<IReadOnlyList<WatchProvider>> GetProvidersAsync(CancellationToken cancellationToken) => Task.FromResult(Providers);

    public Task<PersonDetails?> GetPersonAsync(int personId, CancellationToken cancellationToken)
    {
        if (!_people.TryGetValue(personId, out var p))
        {
            return Task.FromResult<PersonDetails?>(null);
        }

        IReadOnlyList<PersonCredit> credits = [.. p.Credits
            .Where(c => _films.ContainsKey(c.FilmId))
            .Select(c => new PersonCredit(ToCatalog(_films[c.FilmId].Film, _films[c.FilmId].Vote), c.AsDirector ? null : "Rôle", c.AsDirector))];
        return Task.FromResult<PersonDetails?>(new PersonDetails(personId, p.Name, "Biographie de " + p.Name, null, p.Department, "1970-01-01", "Paris", credits));
    }

    public Task<IReadOnlyList<ReleaseDate>> GetReleaseDatesAsync(TmdbId id, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReleaseDate>>(_releaseDates.TryGetValue(id.Value, out var dates) ? [.. dates.OrderBy(d => d.Date)] : []);

    private static CatalogFilm ToCatalog(Film f, double vote) =>
        new(f.Id, f.Title, f.OriginalTitle, f.Year, f.PosterPath, f.Genres, vote, 1000, 10);
}
