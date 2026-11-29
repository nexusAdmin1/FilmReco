using System.Collections.Concurrent;
using FilmReco.Application.Abstractions;
using FilmReco.Application.Common;
using FilmReco.Application.Profile;
using FilmReco.Application.Ranking;
using FilmReco.Application.Settings;
using FilmReco.Domain.Films;

namespace FilmReco.Application.Releases;

/// <summary>Sortie en salles ou en numérique (VOD : achat, location ou streaming).</summary>
public enum ReleaseKind
{
    Cinema,
    Digital,
}

/// <param name="Date">Date de sortie pour le type demandé.</param>
/// <param name="Country">Pays de cette sortie : la France pour le cinéma, le premier pays où le film sort en numérique sinon.</param>
public sealed record ReleaseFilm(DateOnly Date, string Country, RankedFilm Film);

/// <param name="Month">Premier jour du mois affiché.</param>
public sealed record ReleasesView(DateOnly Month, string Kind, bool ProfileIsEmpty, IReadOnlyList<ReleaseFilm> Films);

/// <summary>
/// Calendrier des sorties du mois, sans les films déjà vus ni écartés, chacun avec son score d'affinité :
/// - cinéma : sorties en salles dans le pays configuré (France) ;
/// - numérique : première sortie numérique dans le monde (en VO, un film sorti en VOD au Canada est déjà regardable).
/// </summary>
public sealed class GetReleases(
    IFilmCatalog catalog,
    TasteProfileLoader profileLoader,
    UserLibrary library,
    FilmRanker ranker,
    PlatformSettings platforms,
    ICurrentUser currentUser,
    TimeProvider clock)
{
    public const int MaxFilms = 60;
    private const int DiscoverPages = 5;
    private const int MaxParallelCalls = 6;

    /// <summary>Au-delà, TMDB n'a presque rien de fiable : inutile de multiplier les appels.</summary>
    private const int MaxMonthsAway = 24;

    public static ReleaseKind? ParseKind(string? kind) => kind switch
    {
        "cinema" => ReleaseKind.Cinema,
        "digital" => ReleaseKind.Digital,
        _ => null,
    };

    public async Task<ReleasesView> HandleAsync(int year, int month, string? kind, bool onlyMyPlatforms, CancellationToken cancellationToken)
    {
        var releaseKind = ParseKind(kind) ?? throw new InvalidInputException("Type de sortie inconnu (cinema ou digital).");
        if (month is < 1 or > 12 || year is < 1900 or > 2200)
        {
            throw new InvalidInputException("Mois invalide.");
        }

        var first = new DateOnly(year, month, 1);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var monthsAway = Math.Abs((first.Year - today.Year) * 12 + first.Month - today.Month);
        if (monthsAway > MaxMonthsAway)
        {
            throw new InvalidInputException($"Choisissez un mois à moins de {MaxMonthsAway} mois d'aujourd'hui.");
        }

        var last = first.AddMonths(1).AddDays(-1);
        ReleaseType[] types = releaseKind == ReleaseKind.Cinema
            ? [ReleaseType.TheatricalLimited, ReleaseType.Theatrical]
            : [ReleaseType.Digital];

        // Les films à venir n'ont pas encore de votes : pas de seuil, triés par popularité.
        var cinema = releaseKind == ReleaseKind.Cinema;
        var query = new DiscoverQuery(
            MinVoteCount: 0, ReleasedFrom: first, ReleasedTo: last, ReleaseTypes: types, ReleaseInMyRegionOnly: cinema);
        var pages = await Task.WhenAll(Enumerable.Range(1, DiscoverPages)
            .Select(page => Tmdb.OrEmptyAsync(() => catalog.DiscoverAsync(query, page, cancellationToken))));

        var (profile, _) = await profileLoader.LoadAsync(currentUser.Id, cancellationToken);
        var snapshot = await library.LoadAsync(currentUser.Id, cancellationToken);
        var ranked = await ranker.RankAsync(
            profile,
            pages.SelectMany(p => p),
            snapshot,
            new RankingOptions(Limit: MaxFilms, DetailsBudget: MaxFilms, ProviderIds: await platforms.FilterAsync(onlyMyPlatforms, cancellationToken)),
            cancellationToken);

        // La date exacte pour ce type de sortie (la liste TMDB ne donne que la première sortie mondiale).
        var dates = new ConcurrentDictionary<int, ReleaseDate>();
        await Parallel.ForEachAsync(
            ranked,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelCalls, CancellationToken = cancellationToken },
            async (film, ct) =>
            {
                var releases = await Tmdb.OrEmptyAsync(() => catalog.GetReleaseDatesAsync(new TmdbId(film.TmdbId), ct));
                var candidates = releases.Where(r => types.Contains(r.Type)).OrderBy(r => r.Date).ThenByDescending(r => r.InMyRegion);
                var release = cinema
                    // Cinéma : la sortie en France ce mois-ci.
                    ? candidates.FirstOrDefault(r => r.InMyRegion && r.Date >= first && r.Date <= last)
                    // Numérique : la toute première sortie, où que ce soit (sortie en VOD le mois dernier = plus une nouveauté).
                    : candidates.FirstOrDefault();
                if (release is not null && release.Date >= first && release.Date <= last)
                {
                    dates[film.TmdbId] = release;
                }
            });

        var films = ranked
            .Where(f => dates.ContainsKey(f.TmdbId))
            .Select(f => new ReleaseFilm(dates[f.TmdbId].Date, dates[f.TmdbId].Country, f))
            .OrderBy(r => r.Date)
            .ThenByDescending(r => r.Film.Score)
            .ToList();

        return new ReleasesView(first, cinema ? "cinema" : "digital", profile.IsEmpty, films);
    }
}
