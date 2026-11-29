namespace FilmReco.Domain.Films;

/// <summary>
/// Identifiant TMDB d'un film : c'est l'identifiant pivot de toute l'application.
/// </summary>
public readonly record struct TmdbId
{
    public TmdbId(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        Value = value;
    }

    public int Value { get; }

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
