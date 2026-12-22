using System.Text.RegularExpressions;

namespace Nsp.Automation.Core;

public sealed record IoReportRow(string Pin, string WireColor, string? PinNote, string[] Labels);

/// <summary>Parses the wire caption NSP shows for each IO Report row, such as "[GY/R], C6" or "[W], A23, CAN 1 H".</summary>
public static partial class IoReportRows
{
    [GeneratedRegex(@"^\s*\[(?<color>[A-Z]{1,2}(?:/[A-Z]{1,2})?)\],\s*(?<pin>[A-Z]\d{1,2})(?:,\s*(?<note>.+?))?\s*$")]
    private static partial Regex Caption();

    /// <summary>Each group holds the labels of one row. Groups without a wire caption are ignored.
    /// Labels are returned as shown and in NSP's order; none is guessed to be the function.</summary>
    public static IoReportRow[] Parse(IEnumerable<IEnumerable<string>> groups)
    {
        var rows = new List<IoReportRow>();
        foreach (var group in groups)
        {
            var labels = group.Select(l => l.Trim()).Where(l => l.Length > 0 && l != "----").ToArray();
            foreach (var label in labels)
            {
                var match = Caption().Match(label);
                if (match.Success) rows.Add(new(match.Groups["pin"].Value, match.Groups["color"].Value,
                    match.Groups["note"].Success ? match.Groups["note"].Value : null, labels.Where(l => !Caption().IsMatch(l)).ToArray()));
            }
        }
        return rows.OrderBy(r => r.Pin[0]).ThenBy(r => int.Parse(r.Pin[1..])).ToArray();
    }
}
