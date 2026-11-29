namespace FilmReco.Domain.Taste;

/// <summary>
/// Poids d'une valeur (un genre, un réalisateur, une décennie…) dans le profil.
/// </summary>
/// <param name="Key">La valeur : « Thriller », « Michael Mann », « 1990 », « US », « 90-119 »…</param>
/// <param name="FilmCount">Nombre de films vus ayant cette valeur.</param>
/// <param name="RatedCount">Parmi eux, nombre de films notés.</param>
/// <param name="AverageRating">Note moyenne de ces films (null si aucun n'est noté).</param>
/// <param name="Affinity">Affinité entre -1 (rejet) et +1 (coup de cœur), 0 = neutre.</param>
public sealed record TasteWeight(string Key, int FilmCount, int RatedCount, double? AverageRating, double Affinity);
