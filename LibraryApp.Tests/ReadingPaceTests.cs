using LibraryApp.Service;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class ReadingPaceTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(300, 72, 100)]
    [InlineData(120, 12, 240)]
    [InlineData(100, 36, 66.6666666667)]
    public void PaceUsesElapsedFractionalDays(int pages, int hours, double expected)
    {
        Assert.Equal(expected, ReadingPaceCalculator.Calculate(pages, Start, Start.AddHours(hours)), 7);
    }

    [Theory]
    [InlineData(0, 24)]
    [InlineData(-1, 24)]
    [InlineData(100, 0)]
    [InlineData(100, -24)]
    public void InvalidPagesOrDurationAreRejected(int pages, int hours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReadingPaceCalculator.Calculate(pages, Start, Start.AddHours(hours)));
    }
}
