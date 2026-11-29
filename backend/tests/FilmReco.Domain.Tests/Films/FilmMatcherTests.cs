using FilmReco.Domain.Films;

namespace FilmReco.Domain.Tests.Films;

public class FilmMatcherTests
{
    private static FilmCandidate C(int id, string title, int? year, double popularity = 1, string? original = null) =>
        new(new TmdbId(id), title, original ?? title, year, popularity);

    [Fact]
    public void Exact_title_and_year_wins_over_more_popular_homonym()
    {
        var candidates = new[] { C(1, "Dune", 2021, popularity: 100), C(2, "Dune", 1984, popularity: 20) };

        Assert.Equal(2, FilmMatcher.FindBestMatch("Dune", 1984, candidates)?.Id.Value);
    }

    [Fact]
    public void Title_comparison_ignores_case_accents_and_punctuation()
    {
        var candidates = new[] { C(1, "Amélie", 2001) };

        Assert.Equal(1, FilmMatcher.FindBestMatch("AMELIE!", 2001, candidates)?.Id.Value);
    }

    [Fact]
    public void Original_title_also_matches()
    {
        var candidates = new[] { C(129, "Spirited Away", 2001, original: "千と千尋の神隠し") };

        Assert.Equal(129, FilmMatcher.FindBestMatch("千と千尋の神隠し", 2001, candidates)?.Id.Value);
    }

    [Fact]
    public void Year_off_by_one_is_accepted_when_title_matches()
    {
        var candidates = new[] { C(1, "Parasite", 2020) };

        Assert.Equal(1, FilmMatcher.FindBestMatch("Parasite", 2019, candidates)?.Id.Value);
    }

    [Fact]
    public void Single_result_of_same_year_is_accepted_even_if_title_differs()
    {
        var candidates = new[] { C(1, "The Wailing", 2016), C(2, "Something else", 2010) };

        Assert.Equal(1, FilmMatcher.FindBestMatch("Goksung", 2016, candidates)?.Id.Value);
    }

    [Fact]
    public void Several_results_of_same_year_with_other_titles_is_ambiguous()
    {
        var candidates = new[] { C(1, "A", 2016), C(2, "B", 2016) };

        Assert.Null(FilmMatcher.FindBestMatch("C", 2016, candidates));
    }

    [Fact]
    public void Wrong_year_and_wrong_title_gives_no_match()
    {
        var candidates = new[] { C(1, "Heat", 1995) };

        Assert.Null(FilmMatcher.FindBestMatch("Heat", 2010, candidates));
    }

    [Fact]
    public void Without_year_only_a_unique_title_matches()
    {
        Assert.Equal(1, FilmMatcher.FindBestMatch("Heat", null, [C(1, "Heat", 1995)])?.Id.Value);
        Assert.Null(FilmMatcher.FindBestMatch("Dune", null, [C(1, "Dune", 2021), C(2, "Dune", 1984)]));
    }

    [Fact]
    public void No_candidates_gives_no_match()
    {
        Assert.Null(FilmMatcher.FindBestMatch("Heat", 1995, []));
    }

    [Theory]
    [InlineData("Crouching Tiger, Hidden Dragon", "crouching tiger hidden dragon")]
    [InlineData("Fast & Furious", "fast and furious")]
    [InlineData("  Léon:  The Professional ", "leon the professional")]
    [InlineData("WALL·E", "walle")]
    public void Normalize_examples(string input, string expected)
    {
        Assert.Equal(expected, FilmMatcher.Normalize(input));
    }
}
