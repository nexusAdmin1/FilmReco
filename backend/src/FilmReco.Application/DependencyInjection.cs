using FilmReco.Application.Films;
using FilmReco.Application.Friends;
using FilmReco.Application.Import;
using FilmReco.Application.Library;
using FilmReco.Application.People;
using FilmReco.Application.Profile;
using FilmReco.Application.Quiz;
using FilmReco.Application.Ranking;
using FilmReco.Application.Releases;
using FilmReco.Application.Search;
using FilmReco.Application.Settings;
using FilmReco.Application.Stats;
using FilmReco.Application.Suggestions;
using FilmReco.Application.Watchlist;
using Microsoft.Extensions.DependencyInjection;

namespace FilmReco.Application;

public static class DependencyInjection
{
    /// <summary>Enregistre les cas d'usage (un dossier par fonctionnalité).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<FilmCache>();
        services.AddScoped<SearchCatalog>();

        services.AddScoped<ImportLetterboxdExport>();
        services.AddScoped<MatchPendingEntries>();
        services.AddScoped<GetImportStatus>();

        services.AddScoped<UnmatchedEntries>();

        services.AddScoped<TasteProfileLoader>();
        services.AddScoped<GetTasteProfile>();

        services.AddScoped<UserLibrary>();
        services.AddScoped<FilmRanker>();
        services.AddScoped<SearchFilms>();
        services.AddScoped<GetSuggestions>();
        services.AddScoped<GetQuizResults>();

        services.AddScoped<FilmMarks>();
        services.AddScoped<GetWatchlist>();
        services.AddScoped<GetFilmDetails>();
        services.AddScoped<GetSimilarFilms>();
        services.AddScoped<PlatformSettings>();

        services.AddScoped<TasteCandidates>();
        services.AddScoped<GetExplorations>();
        services.AddScoped<GetPerson>();
        services.AddScoped<GetStats>();
        services.AddScoped<FriendList>();
        services.AddScoped<GetTogether>();
        services.AddScoped<GetReleases>();

        return services;
    }
}
