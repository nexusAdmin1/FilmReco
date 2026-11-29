using FilmReco.Domain.Common;
using FilmReco.Domain.Films;
using FilmReco.Domain.Library;

namespace FilmReco.Domain.Tests.Library;

public class LibraryEntryTests
{
    private static LibraryEntry NewEntry() => new(UserId.New(), "Heat", 1995, null);

    [Fact]
    public void New_entry_is_pending()
    {
        Assert.Equal(MatchStatus.Pending, NewEntry().Status);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(3.5)]
    [InlineData(5)]
    public void Valid_half_star_ratings_are_accepted_and_imply_watched(decimal rating)
    {
        var entry = NewEntry();

        entry.Rate(rating);

        Assert.Equal(rating, entry.Rating);
        Assert.True(entry.Watched);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5.5)]
    [InlineData(3.2)]
    public void Invalid_ratings_are_rejected(decimal rating)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewEntry().Rate(rating));
    }

    [Fact]
    public void Last_watched_date_keeps_the_most_recent()
    {
        var entry = NewEntry();

        entry.MarkWatched(new DateOnly(2024, 5, 1));
        entry.MarkWatched(new DateOnly(2021, 1, 1));
        entry.MarkWatched(null);

        Assert.Equal(new DateOnly(2024, 5, 1), entry.LastWatchedOn);
    }

    [Fact]
    public void Manual_match_sets_status_and_id()
    {
        var entry = NewEntry();
        entry.MarkUnmatched();

        entry.MatchManually(new TmdbId(949));

        Assert.Equal(MatchStatus.ManuallyMatched, entry.Status);
        Assert.Equal(949, entry.TmdbId?.Value);
    }
}
