namespace FilmReco.Domain.Taste;

/// <summary>
/// Score d'affinité entre le profil de goût et un film candidat, borné à [0, 100].
/// C'est la valeur commune aux trois fonctionnalités (suggestions, questionnaire, recherche).
/// </summary>
public readonly record struct AffinityScore : IComparable<AffinityScore>
{
    public const double Min = 0;
    public const double Max = 100;

    private AffinityScore(double value) => Value = value;

    public double Value { get; }

    /// <summary>Crée un score en le ramenant dans les bornes [0, 100].</summary>
    public static AffinityScore From(double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException("Le score ne peut pas être NaN.", nameof(value));
        }

        return new AffinityScore(Math.Clamp(value, Min, Max));
    }

    public int CompareTo(AffinityScore other) => Value.CompareTo(other.Value);

    public static bool operator <(AffinityScore left, AffinityScore right) => left.CompareTo(right) < 0;
    public static bool operator >(AffinityScore left, AffinityScore right) => left.CompareTo(right) > 0;
    public static bool operator <=(AffinityScore left, AffinityScore right) => left.CompareTo(right) <= 0;
    public static bool operator >=(AffinityScore left, AffinityScore right) => left.CompareTo(right) >= 0;
}
