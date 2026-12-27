using System.Globalization;

namespace Nsp.TuningTables;

/// <summary>
/// Read-only fallback for table axes when the axis setup dialog cannot be used: take the
/// breakpoints from the live grid's own headers. Never used by a write, which must keep
/// reading and comparing the real axis setup.
/// </summary>
public static class TableReadAxes
{
    /// <summary>
    /// Returns the axes the headers can prove, or null when they cannot describe the grid
    /// (for example a multi-row table whose row headers carry no numbers).
    /// A one-row table has no row axis, so a text row header such as "Row 1" is ignored.
    /// </summary>
    public static (double[] Rows, double[] Columns)? FromHeaders(int rowCount, int columnCount,
        IReadOnlyList<string> rowHeaders, IReadOnlyList<string> columnHeaders)
    {
        if (rowCount < 1 || columnCount < 1) return null;
        var columns = Numbers(columnHeaders);
        // A one-cell table may have no headers at all (a scalar shown as a grid).
        if (columns is null || (columns.Length != columnCount && !(columnCount == 1 && columns.Length == 0))) return null;
        if (rowCount == 1) return ([], columns);
        var rows = Numbers(rowHeaders);
        if (rows is null || rows.Length != rowCount) return null;
        return (rows, columns);
    }

    private static double[]? Numbers(IReadOnlyList<string> headers)
    {
        var result = new double[headers.Count];
        for (var i = 0; i < headers.Count; i++)
            if (!double.TryParse(headers[i], NumberStyles.Float, CultureInfo.InvariantCulture, out result[i]) || !double.IsFinite(result[i]))
                return null;
        return result;
    }
}
