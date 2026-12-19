using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Novolis.Markup.Markdown.Documents;

/// <summary>
/// Rewrites CSS custom properties and <c>color-mix()</c> to concrete values
/// so Svg.Skia can paint Mermaid diagrams.
/// </summary>
static class SvgCssFlatten
{
    static readonly Regex CustomProperty = new(
        @"--([A-Za-z0-9_-]+)\s*:\s*([^;{}'""<>]+)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    internal static byte[] Apply(byte[] bytes)
    {
        var svg = Encoding.UTF8.GetString(bytes);
        if (svg.IndexOf("var(", StringComparison.Ordinal) < 0
            && svg.IndexOf("color-mix(", StringComparison.OrdinalIgnoreCase) < 0)
            return bytes;

        var flat = Flatten(svg);
        return Encoding.UTF8.GetBytes(flat);
    }

    internal static string Flatten(string svg)
    {
        var vars = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in CustomProperty.Matches(svg))
            vars["--" + match.Groups[1].Value] = match.Groups[2].Value.Trim();

        for (var pass = 0; pass < 8; pass++)
        {
            var changed = false;
            foreach (var key in vars.Keys.ToArray())
            {
                var resolved = ResolveFunctions(vars[key], vars);
                if (!string.Equals(resolved, vars[key], StringComparison.Ordinal))
                {
                    vars[key] = resolved;
                    changed = true;
                }
            }

            if (!changed)
                break;
        }

        return ResolveFunctions(svg, vars);
    }

    static string ResolveFunctions(string text, IReadOnlyDictionary<string, string> vars)
    {
        for (var pass = 0; pass < 4096; pass++)
        {
            var next = ReplaceInnermost(text, "color-mix(", mix => EvaluateColorMix(mix, vars));
            next = ReplaceInnermost(next, "var(", value => EvaluateVar(value, vars));
            if (string.Equals(next, text, StringComparison.Ordinal))
                return next;
            text = next;
        }

        return text;
    }

    static string ReplaceInnermost(string text, string token, Func<string, string?> evaluate)
    {
        var start = text.LastIndexOf(token, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
            return text;

        var open = start + token.Length - 1;
        var depth = 0;
        for (var i = open; i < text.Length; i++)
        {
            if (text[i] == '(')
                depth++;
            else if (text[i] == ')')
            {
                depth--;
                if (depth == 0)
                {
                    var inner = text[(open + 1)..i];
                    var replacement = evaluate(inner) ?? text[start..(i + 1)];
                    return text[..start] + replacement + text[(i + 1)..];
                }
            }
        }

        return text;
    }

    static string? EvaluateVar(string inner, IReadOnlyDictionary<string, string> vars)
    {
        var comma = IndexOfTopLevelComma(inner);
        var name = (comma < 0 ? inner : inner[..comma]).Trim();
        if (vars.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value))
            return value;
        if (comma >= 0)
            return inner[(comma + 1)..].Trim();
        return null;
    }

    static string? EvaluateColorMix(string inner, IReadOnlyDictionary<string, string> vars)
    {
        var parts = SplitTopLevel(inner);
        if (parts.Count < 3)
            return null;
        if (!parts[0].Trim().Equals("in srgb", StringComparison.OrdinalIgnoreCase))
            return null;

        if (!TryParseMixColor(parts[1], vars, out var left, out var leftWeight)
            || !TryParseMixColor(parts[2], vars, out var right, out var rightWeight))
            return null;

        if (leftWeight is null && rightWeight is null)
        {
            leftWeight = 0.5f;
            rightWeight = 0.5f;
        }
        else if (leftWeight is null)
            leftWeight = 1f - rightWeight!.Value;
        else if (rightWeight is null)
            rightWeight = 1f - leftWeight.Value;

        var total = leftWeight.Value + rightWeight.Value;
        if (total <= 0f)
            return null;
        var lw = leftWeight.Value / total;
        var rw = rightWeight.Value / total;
        var a = left.A * lw + right.A * rw;
        var r = left.R * lw + right.R * rw;
        var g = left.G * lw + right.G * rw;
        var b = left.B * lw + right.B * rw;
        if (a >= 0.999f)
            return $"#{ToByte(r):x2}{ToByte(g):x2}{ToByte(b):x2}";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"rgba({ToByte(r)}, {ToByte(g)}, {ToByte(b)}, {a:0.###})");
    }

    static bool TryParseMixColor(
        string text,
        IReadOnlyDictionary<string, string> vars,
        out (float R, float G, float B, float A) color,
        out float? weight)
    {
        color = default;
        weight = null;
        var trimmed = ResolveFunctions(text.Trim(), vars);
        var percent = trimmed.LastIndexOf('%');
        if (percent > 0)
        {
            var before = trimmed[..percent].TrimEnd();
            var split = before.LastIndexOf(' ');
            if (split > 0
                && float.TryParse(before[(split + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
            {
                weight = pct / 100f;
                trimmed = before[..split].Trim();
            }
        }

        return TryParseColor(trimmed, out color);
    }

    static bool TryParseColor(string text, out (float R, float G, float B, float A) color)
    {
        color = default;
        if (text.Equals("transparent", StringComparison.OrdinalIgnoreCase))
        {
            color = (0f, 0f, 0f, 0f);
            return true;
        }

        if (text.StartsWith('#') && TryParseHex(text, out color))
            return true;

        if (text.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
            return TryParseRgb(text, out color);

        return false;
    }

    static bool TryParseHex(string text, out (float R, float G, float B, float A) color)
    {
        color = default;
        var hex = text[1..];
        if (hex.Length == 3)
            hex = string.Concat(hex.Select(ch => $"{ch}{ch}"));
        if (hex.Length is not (6 or 8))
            return false;
        if (!int.TryParse(hex[..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
            return false;
        var a = 255;
        if (hex.Length == 8
            && !int.TryParse(hex[6..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a))
            return false;
        color = (((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a / 255f);
        return true;
    }

    static bool TryParseRgb(string text, out (float R, float G, float B, float A) color)
    {
        color = default;
        var open = text.IndexOf('(');
        var close = text.LastIndexOf(')');
        if (open < 0 || close <= open)
            return false;
        var parts = text[(open + 1)..close].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 3 or > 4)
            return false;
        if (!TryParseChannel(parts[0], out var r)
            || !TryParseChannel(parts[1], out var g)
            || !TryParseChannel(parts[2], out var b))
            return false;
        var a = 1f;
        if (parts.Length == 4
            && !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out a))
            return false;
        color = (r, g, b, a);
        return true;
    }

    static bool TryParseChannel(string text, out float value)
    {
        value = 0f;
        if (text.EndsWith('%')
            && float.TryParse(text[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
        {
            value = pct / 100f;
            return true;
        }

        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var raw))
            return false;
        value = raw > 1f ? raw / 255f : raw;
        return true;
    }

    static List<string> SplitTopLevel(string text)
    {
        var parts = new List<string>();
        var start = 0;
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '(')
                depth++;
            else if (text[i] == ')')
                depth--;
            else if (text[i] == ',' && depth == 0)
            {
                parts.Add(text[start..i]);
                start = i + 1;
            }
        }

        parts.Add(text[start..]);
        return parts;
    }

    static int IndexOfTopLevelComma(string text)
    {
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '(')
                depth++;
            else if (text[i] == ')')
                depth--;
            else if (text[i] == ',' && depth == 0)
                return i;
        }

        return -1;
    }

    static int ToByte(float channel) =>
        (int)System.Math.Clamp(MathF.Round(channel * 255f), 0f, 255f);
}
