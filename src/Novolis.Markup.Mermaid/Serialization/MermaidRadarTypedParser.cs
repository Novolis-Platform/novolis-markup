using System.Globalization;
using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidRadarTypedParser
{
    internal static RadarChart Parse(IReadOnlyList<string> body)
    {
        string? title = null;
        var chart = new RadarChart();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (TryTitle(ref title, ref chart, line))
                continue;
            if (TryAxis(chart, line))
                continue;
            if (TryCurve(chart, line))
                continue;
            TryOptions(chart, line);
        }

        return chart;
    }

    private static bool TryTitle(ref string? title, ref RadarChart chart, string line)
    {
        if (!line.StartsWith("title ", StringComparison.Ordinal))
            return false;
        title = line["title ".Length..].Trim();
        chart = new RadarChart(title);
        return true;
    }

    private static bool TryAxis(RadarChart chart, string line)
    {
        if (!line.StartsWith("axis ", StringComparison.Ordinal))
            return false;
        var axes = line["axis ".Length..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        chart.WithAxes(axes);
        return true;
    }

    private static bool TryCurve(RadarChart chart, string line)
    {
        if (!line.StartsWith("curve ", StringComparison.Ordinal))
            return false;

        var m = Regex.Match(line, @"^curve\s+(\S+)\[""([^""]+)""\]\{(.+)\}$");
        if (m.Success)
        {
            var values = m.Groups[3].Value.Split(',', StringSplitOptions.TrimEntries).Select(MermaidTypedParseCommon.ParseDouble).ToArray();
            chart.AddCurve(m.Groups[1].Value, m.Groups[2].Value, values);
        }

        return true;
    }

    private static void TryOptions(RadarChart chart, string line)
    {
        if (line.StartsWith("max ", StringComparison.Ordinal)
            && double.TryParse(line[4..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var max))
            chart.WithMax(max);
        else if (line.StartsWith("graticule ", StringComparison.Ordinal))
            chart.WithGraticule(line["graticule ".Length..].Trim());
    }
}