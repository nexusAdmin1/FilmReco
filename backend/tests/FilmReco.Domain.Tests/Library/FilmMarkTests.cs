using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;

namespace FilmReco.Domain.Tests.Library;

public class FilmMarkTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Seen_film_can_be_rated_and_mark_can_change()
    {
        var mark = new FilmMark(new UserId(Guid.NewGuid()), new TmdbId(1), MarkKind.Seen, 4.5m, Now);
        Assert.Equal(4.5m, mark.Rating);

        mark.Change(MarkKind.ToWatch, null, Now.AddDays(1));
        Assert.Equal(MarkKind.ToWatch, mark.Kind);
        Assert.Null(mark.Rating);
    }

    [Theory]
    [InlineData(MarkKind.ToWatch, 3.0)]
    [InlineData(MarkKind.Seen, 3.3)]
    [InlineData(MarkKind.Seen, 6.0)]
    public void Invalid_rating_is_rejected(MarkKind kind, double rating) =>
        Assert.ThrowsAny<ArgumentException>(() => new FilmMark(new UserId(Guid.NewGuid()), new TmdbId(1), kind, (decimal)rating, Now));
}
