using Core.Reports;
using Xunit;

namespace Core.Tests;

public sealed class ReportServiceTests
{
    private static readonly string[] ExpectedReaderIds = ["R-001", "R-002"];

    [Theory]
    [InlineData(2026, 10, 19, 0)]
    [InlineData(2026, 10, 30, 1)]
    public void OverdueCountsOnlyActivePastDueLoans(
        int year,
        int month,
        int day,
        int expected)
    {
        DateTime today = new(year, month, day);

        int actual = ReportService.Overdue(
            TestData.OverdueLoans(),
            today).Count;

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TopReadersIsDeterministic()
    {
        var result = ReportService.TopReaders(
            TestData.Readers(),
            TestData.ReaderLoans(),
            2);

        Assert.Equal(
            ExpectedReaderIds,
            result.Select(line => line.ReaderId));
    }
}
