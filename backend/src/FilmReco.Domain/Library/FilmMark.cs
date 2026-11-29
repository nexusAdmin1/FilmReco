using FilmReco.Domain.Common;
using FilmReco.Domain.Films;

namespace FilmReco.Domain.Library;

/// <summary>Ce que l'utilisateur a dit d'un film depuis FilmReco (indépendamment de Letterboxd).</summary>
public enum MarkKind
{
    /// <summary>« À voir » : rejoint ma watchlist FilmReco et sort des suggestions.</summary>
    ToWatch = 0,

    /// <summary>« Pas pour moi » : n'est plus jamais proposé.</summary>
    NotInterested = 1,

    /// <summary>« Déjà vu » : vu hors Letterboxd, éventuellement noté ; compte dans le profil.</summary>
    Seen = 2,
}

/// <summary>
/// Marque posée sur un film par un utilisateur. Une seule marque par (utilisateur, film) :
/// en poser une nouvelle remplace la précédente. Stockée à part des entrées Letterboxd
/// pour qu'un réimport ne l'écrase jamais.
/// </summary>
public sealed class FilmMark
{
    private FilmMark() { } // EF Core

    public FilmMark(UserId userId, TmdbId tmdbId, MarkKind kind, decimal? rating, DateTimeOffset now)
    {
        UserId = userId;
        TmdbId = tmdbId;
        Change(kind, rating, now);
    }

    public UserId UserId { get; private set; }
    public TmdbId TmdbId { get; private set; }
    public MarkKind Kind { get; private set; }

    /// <summary>Note de 0,5 à 5 par demi-étoile, seulement pour « Déjà vu ».</summary>
    public decimal? Rating { get; private set; }

    public DateTimeOffset MarkedAt { get; private set; }

    public void Change(MarkKind kind, decimal? rating, DateTimeOffset now)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Marque inconnue.");
        }

        if (rating is not null && kind != MarkKind.Seen)
        {
            throw new ArgumentException("Seul un film « Déjà vu » peut être noté.", nameof(rating));
        }

        if (rating is { } r && (r is < 0.5m or > 5m || r * 2 != decimal.Truncate(r * 2)))
        {
            throw new ArgumentOutOfRangeException(nameof(rating), rating, "La note doit aller de 0,5 à 5 par demi-étoile.");
        }

        Kind = kind;
        Rating = rating;
        MarkedAt = now;
    }
}
