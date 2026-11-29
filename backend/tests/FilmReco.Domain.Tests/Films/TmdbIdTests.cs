using FilmReco.Domain.Films;

namespace FilmReco.Domain.Tests.Films;

public class TmdbIdTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_non_positive_values(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TmdbId(value));
    }

    [Fact]
    public void Equal_ids_are_equal()
    {
        Assert.Equal(new TmdbId(550), new TmdbId(550));
    }
}
