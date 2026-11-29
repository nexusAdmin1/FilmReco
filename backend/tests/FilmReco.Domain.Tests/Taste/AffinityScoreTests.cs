using FilmReco.Domain.Taste;

namespace FilmReco.Domain.Tests.Taste;

public class AffinityScoreTests
{
    [Theory]
    [InlineData(-10, 0)]
    [InlineData(0, 0)]
    [InlineData(42.5, 42.5)]
    [InlineData(100, 100)]
    [InlineData(250, 100)]
    public void From_clamps_value_between_0_and_100(double input, double expected)
    {
        Assert.Equal(expected, AffinityScore.From(input).Value);
    }

    [Fact]
    public void From_rejects_NaN()
    {
        Assert.Throws<ArgumentException>(() => AffinityScore.From(double.NaN));
    }

    [Fact]
    public void Scores_are_ordered_by_value()
    {
        var scores = new[] { AffinityScore.From(30), AffinityScore.From(90), AffinityScore.From(60) };

        var sorted = scores.OrderDescending().Select(s => s.Value);

        Assert.Equal([90d, 60d, 30d], sorted);
    }
}
