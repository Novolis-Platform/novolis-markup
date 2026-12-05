using System.Globalization;

namespace Novolis.Markup.Mermaid;

internal static class MermaidPieTypedParser
{
    internal static PieChart Parse(string header, IReadOnlyList<string> body)
    {
        var show = header.Contains("showData", StringComparison.OrdinalIgnoreCase);
        var title = "Pie";
        var values = new List<ChartValue>();
        foreach (var raw in body)
            ApplyLine(raw, ref show, ref title, values);

        var pie = new PieChart(title, show);
        pie.AddValues(values);
        return pie;
    }

    private static void ApplyLine(string raw, ref bool show, ref string title, List<ChartValue> values)
    {
        var line = MermaidSourceReader.Meaningful(raw);
        if (line is null)
            return;
        if (line.Equals("showData", StringComparison.OrdinalIgnoreCase))
        {
            show = true;
            return;
        }

        if (line.StartsWith("title ", StringComparison.Ordinal))
        {
            title = line["title ".Length..].Trim();
            return;
        }

        TryAddValue(line, values);
    }

    private static void TryAddValue(string line, List<ChartValue> values)
    {
        var parts = line.Split(':', 2);
        if (parts.Length != 2)
            return;
        if (double.TryParse(MermaidTypedParseCommon.Unquote(parts[0].Trim()), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)
            is false && double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out n))
            values.Add(new ChartValue(MermaidTypedParseCommon.Unquote(parts[0].Trim()), n));
    }
}