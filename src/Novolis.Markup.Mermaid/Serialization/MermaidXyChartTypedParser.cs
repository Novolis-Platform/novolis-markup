using System.Globalization;
using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidXyChartTypedParser
{
    internal static XyChart Parse(string header, IReadOnlyList<string> body)
    {
        string? title = null;
        var chart = new XyChart();
        var horizontal = header.Contains("horizontal", StringComparison.OrdinalIgnoreCase);
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            MermaidXyChartLineApplicator.Apply(ref chart, ref title, horizontal, line);
        }

        return FinalizeChart(chart, title, horizontal);
    }

    internal static XyChart ApplyXAxis(XyChart chart, string? title, bool horizontal, string rest)
    {
        MermaidTypedParseCommon.ParseXyAxis(rest, isX: true, out var axisTitle, out var cats, out var range);
        chart = new XyChart(title);
        if (horizontal)
            chart.Horizontal();
        if (cats.Length > 0)
            chart.WithXAxis(axisTitle, cats);
        else if (range is not null)
            ApplyXRange(chart, axisTitle, range);
        else if (axisTitle is not null)
            chart.WithXAxis(axisTitle);
        return chart;
    }

    static void ApplyXRange(XyChart chart, string? axisTitle, string range)
    {
        var bounds = range.Split("-->", StringSplitOptions.TrimEntries);
        if (bounds.Length == 2)
        {
            chart.WithXAxisRange(
                axisTitle,
                MermaidTypedParseCommon.ParseDouble(bounds[0]),
                MermaidTypedParseCommon.ParseDouble(bounds[1]));
        }
    }

    internal static XyChart ApplyYAxis(XyChart chart, string? title, bool horizontal, string rest)
    {
        MermaidTypedParseCommon.ParseXyAxis(rest, isX: false, out var axisTitle, out _, out var range);
        double? min = null;
        double? max = null;
        if (range is not null)
        {
            var bounds = range.Split("-->", StringSplitOptions.TrimEntries);
            if (bounds.Length == 2)
            {
                min = MermaidTypedParseCommon.ParseDouble(bounds[0]);
                max = MermaidTypedParseCommon.ParseDouble(bounds[1]);
            }
        }

        if (chart.Title is null && title is not null)
        {
            chart = new XyChart(title);
            if (horizontal)
                chart.Horizontal();
        }

        chart.WithYAxis(axisTitle, min, max);
        return chart;
    }

    internal static void ApplySeries(string line, XyChart chart)
    {
        var isBar = line.StartsWith("bar ", StringComparison.Ordinal);
        var rest = line[(isBar ? 4 : 5)..].Trim();
        string? name = null;
        if (rest.StartsWith('"'))
        {
            var end = rest.IndexOf('"', 1);
            if (end > 0)
            {
                name = rest[1..end];
                rest = rest[(end + 1)..].Trim();
            }
        }

        var values = Regex.Matches(rest, @"-?\d+(?:\.\d+)?")
            .Select(m => MermaidTypedParseCommon.ParseDouble(m.Value))
            .ToArray();
        if (isBar)
            chart.Bar(name, values);
        else
            chart.Line(name, values);
    }

    static XyChart FinalizeChart(XyChart chart, string? title, bool horizontal)
    {
        if (chart.Title is not null || title is null)
            return chart;

        var named = new XyChart(title);
        if (horizontal)
            named.Horizontal();
        foreach (var s in chart.Series)
            named.AddSeries(s);
        return named;
    }
}