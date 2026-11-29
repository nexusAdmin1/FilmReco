using FilmReco.Domain.Films;

namespace FilmReco.Domain.Taste;

/// <summary>Un film vu, avec la note éventuelle donnée sur Letterboxd (0,5 à 5).</summary>
public sealed record WatchedFilm(Film Film, decimal? Rating);

/// <summary>Indice de goût sur un film non vu (« À voir » : +, « Pas pour moi » : −).</summary>
public sealed record TasteHint(Film Film, double Signal);
