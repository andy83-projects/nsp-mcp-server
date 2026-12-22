namespace Nsp.Automation.Core;

public static class SendKeysText
{
    /// <summary>Escape literal text for SendKeys, where + ^ % ~ ( ) { } [ ] are commands.</summary>
    public static string Escape(string text)
    {
        if (text.Any(char.IsControl)) throw new ArgumentException("Control characters cannot be typed as text.");
        return string.Concat(text.Select(c => "+^%~(){}[]".Contains(c) ? "{" + c + "}" : c.ToString()));
    }
}
