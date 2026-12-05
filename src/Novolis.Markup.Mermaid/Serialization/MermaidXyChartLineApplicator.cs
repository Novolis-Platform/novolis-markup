namespace Novolis.Markup.Mermaid;

internal static class MermaidXyChartLineApplicator
{
    internal static void Apply(
        ref XyChart chart,
        ref string? title,
        bool horizontal,
        string line)
    {
        if (line.StartsWith("title ", StringComparison.Ordinal))
        {
            title = MermaidTypedParseCommon.Unquote(line["title ".Length..].Trim());
            return;
        }

        if (line.StartsWith("x-axis ", StringComparison.Ordinal))
        {
            chart = MermaidXyChartTypedParser.ApplyXAxis(chart, title, horizontal, line["x-axis ".Length..].Trim());
            return;
        }

        if (line.StartsWith("y-axis ", StringComparison.Ordinal))
        {
            chart = MermaidXyChartTypedParser.ApplyYAxis(chart, title, horizontal, line["y-axis ".Length..].Trim());
            return;
        }

        if (line.StartsWith("bar ", StringComparison.Ordinal)
            || line.StartsWith("line ", StringComparison.Ordinal))
            MermaidXyChartTypedParser.ApplySeries(line, chart);
    }
}