namespace Nsp.Automation.Core;

public static class MapFileNames
{
    /// <summary>Files that are the requested map name, exactly or with NSP's version tag inserted
    /// before the extension ("name.nexR3-1-37-0.nexmap").</summary>
    public static string[] Matching(string requested, IEnumerable<string> files)
    {
        const string extension = ".nexmap";
        if (!requested.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Expected a .nexmap name.");
        var stem = requested[..^extension.Length];
        return files.Where(f => f.Equals(requested, StringComparison.OrdinalIgnoreCase) ||
            (f.StartsWith(stem + ".", StringComparison.OrdinalIgnoreCase) && f.EndsWith(extension, StringComparison.OrdinalIgnoreCase) &&
             f.Length > stem.Length + extension.Length + 1 && !f[(stem.Length + 1)..^extension.Length].Contains('.'))).ToArray();
    }
}
