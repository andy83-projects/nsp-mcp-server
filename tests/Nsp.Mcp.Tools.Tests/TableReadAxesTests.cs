using Nsp.TuningTables;
using Xunit;

namespace Nsp.Mcp.Tools.Tests;

public sealed class TableReadAxesTests
{
    [Fact] public void OneRowTableIgnoresATextRowHeader()
    {
        // Elite 2500 cranking ignition: one row whose header is the text "Row 1".
        var axes = TableReadAxes.FromHeaders(1, 3, ["Row 1"], ["-40", "32", "212"]);
        Assert.NotNull(axes);
        Assert.Empty(axes.Value.Rows);
        Assert.Equal([-40d, 32d, 212d], axes.Value.Columns);
    }

    [Fact] public void OneRowTableWithNoRowHeaderUsesColumnHeaders()
    {
        var axes = TableReadAxes.FromHeaders(1, 8, [], ["6.00", "8.00", "10.00", "12.00", "13.00", "14.00", "15.00", "16.00"]);
        Assert.Equal([6d, 8d, 10d, 12d, 13d, 14d, 15d, 16d], axes!.Value.Columns);
    }

    [Fact] public void ScalarShownAsOneCellGridHasNoAxes()
    {
        var axes = TableReadAxes.FromHeaders(1, 1, [], []);
        Assert.NotNull(axes);
        Assert.Empty(axes.Value.Rows); Assert.Empty(axes.Value.Columns);
    }

    [Fact] public void MultiRowTableNeedsNumericRowHeaders()
    {
        Assert.Null(TableReadAxes.FromHeaders(2, 2, ["Row 1", "Row 2"], ["0", "1"]));
        Assert.Null(TableReadAxes.FromHeaders(2, 2, [], ["0", "1"]));
        var axes = TableReadAxes.FromHeaders(2, 2, ["7000", "6500"], ["0", "1"]);
        Assert.Equal([7000d, 6500d], axes!.Value.Rows);
    }

    [Theory]
    [InlineData(1, 3, new[] { "0", "1" })]            // header count does not match the grid
    [InlineData(1, 2, new[] { "0", "psi" })]          // text in a column header
    [InlineData(1, 2, new[] { "0", "NaN" })]
    [InlineData(0, 2, new[] { "0", "1" })]
    public void HeadersThatCannotDescribeTheGridAreRejected(int rows, int columns, string[] columnHeaders) =>
        Assert.Null(TableReadAxes.FromHeaders(rows, columns, [], columnHeaders));
}
