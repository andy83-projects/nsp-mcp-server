using System.Text.RegularExpressions;

namespace Nsp.TuningTables;

/// <summary>
/// Helpers for reading tables that are not in the write catalog. A table is addressed by
/// its exact help identity (the first line of NSP's help pane for a selected cell), for
/// example "Engine Functions - Overboost Cut - Cut Pressure".
/// </summary>
public static class ReadOnlyTableInventory
{
    private static readonly HashSet<string> Known = new(Elite2500Tables.HelpIdentities, StringComparer.OrdinalIgnoreCase);

    /// <summary>True when the identity was seen in a live survey of a supported ECU.</summary>
    public static bool IsKnown(string helpIdentity) => Known.Contains(helpIdentity.Trim());

    /// <summary>
    /// The text to put in NSP's navigation search to reach a table: its last path segment,
    /// which is the node's own name in the tree ("Cut Pressure", "Flow Rate"). Navigation
    /// then steps through the matches until the exact identity is confirmed, so a segment
    /// shared by several tables is still resolved exactly.
    /// </summary>
    public static string SearchTextFor(string helpIdentity)
    {
        var parts = helpIdentity.Split(" - ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 0 ? helpIdentity.Trim() : parts[^1];
    }

    /// <summary>
    /// A second search to try when the last segment is too generic to reach the table
    /// ("Min RPM" matches many nodes): the parent node's name ("Decel"). Null if there is none.
    /// </summary>
    public static string? ParentSearchTextFor(string helpIdentity)
    {
        var parts = helpIdentity.Split(" - ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length >= 2 ? parts[^2] : null;
    }

    /// <summary>"Elite 2500" for a map file named like "x.e2500-3-10-0.nexmap", otherwise null.</summary>
    public static string? EcuFromMapTitle(string? windowTitle)
    {
        var match = Regex.Match(windowTitle ?? "", @"\.e(\d{3,4})-\d+-\d+-\d+\.nexmap", RegexOptions.IgnoreCase);
        return match.Success ? "Elite " + match.Groups[1].Value : null;
    }
}
