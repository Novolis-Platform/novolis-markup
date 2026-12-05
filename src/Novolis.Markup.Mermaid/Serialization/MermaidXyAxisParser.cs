using System.Globalization;

namespace Novolis.Markup.Mermaid;

internal static class MermaidXyAxisParser
{
    internal static void Parse(
        string rest,
        out string? title,
        out string[] categories,
        out string? range)
    {
        title = null;
        categories = [];
        range = null;
        if (TryBracket(rest, ref title, ref categories))
            return;
        if (TryArrow(rest, ref title, ref range))
            return;
        title = MermaidTypedParseCommon.Unquote(rest);
    }

    private static bool TryBracket(string rest, ref string? title, ref string[] categories)
    {
        var bracket = rest.IndexOf('[');
        if (bracket < 0)
            return false;
        if (bracket > 0)
            title = MermaidTypedParseCommon.Unquote(rest[..bracket].Trim());
        var inner = rest[(bracket + 1)..].Trim().TrimEnd(']');
        categories = inner.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(MermaidTypedParseCommon.Unquote)
            .ToArray();
        return true;
    }

    private static bool TryArrow(string rest, ref string? title, ref string? range)
    {
        var arrow = rest.IndexOf("-->", StringComparison.Ordinal);
        if (arrow <= 0)
            return false;

        var before = rest[..arrow].Trim();
        var after = rest[(arrow + 3)..].Trim();
        var bits = before.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (bits.Length >= 2
            && double.TryParse(bits[^1], NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            title = MermaidTypedParseCommon.Unquote(string.Join(' ', bits[..^1]));
            range = bits[^1] + " --> " + after;
        }
        else
        {
            title = MermaidTypedParseCommon.Unquote(before);
            range = after.Contains("-->", StringComparison.Ordinal)
                ? after
                : before + " --> " + after;
        }

        return true;
    }
}