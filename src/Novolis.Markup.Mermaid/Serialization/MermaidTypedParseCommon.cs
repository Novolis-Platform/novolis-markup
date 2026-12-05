using System.Globalization;
using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidTypedParseCommon
{
    internal static string Unquote(string value)
    {
        value = value.Trim();
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
            return value[1..^1];
        return value;
    }

    internal static double ParseDouble(string value) =>
        double.Parse(value, CultureInfo.InvariantCulture);

    internal static string? EmptyToNull(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    internal static Direction ParseDirection(string token) => token.ToUpperInvariant() switch
    {
        "TD" => Direction.TopDown,
        "BT" => Direction.BottomToTop,
        "RL" => Direction.RightToLeft,
        "LR" => Direction.LeftToRight,
        _ => Direction.TopToBottom,
    };

    internal static void ParseXyAxis(
        string rest,
        bool isX,
        out string? title,
        out string[] categories,
        out string? range)
    {
        _ = isX;
        MermaidXyAxisParser.Parse(rest, out title, out categories, out range);
    }

    internal static string UnwrapMindmap(string text)
    {
        if (ShapeExtensions.TryUnwrap(text, out var label, out _))
            return label;
        if (text.StartsWith(')') && text.EndsWith('(') && text.Length > 2)
            return text[1..^1];
        return text;
    }

    internal static bool TryParseClassRelation(string line, out ClassRelation relation) =>
        MermaidClassRelationParser.TryParse(line, out relation);
}