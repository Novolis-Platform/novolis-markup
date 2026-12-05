namespace Novolis.Markup.Mermaid;

internal static class MermaidFlowchartTypedParser
{
    internal static Flowchart Parse(string header, IReadOnlyList<string> body)
    {
        var dir = Direction.TopToBottom;
        var parts = header.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 1)
            dir = MermaidTypedParseCommon.ParseDirection(parts[1]);
        var chart = new Flowchart(dir);
        foreach (var raw in body)
            ApplyLine(chart, raw);
        return chart;
    }

    private static void ApplyLine(Flowchart chart, string raw)
    {
        var line = MermaidSourceReader.Meaningful(raw);
        if (line is null)
            return;
        if (TrySubgraph(chart, line))
            return;
        if (MermaidFlowchartLineParser.TryParseNamedShape(line, out var named))
        {
            chart.AddNode(named);
            return;
        }

        if (MermaidFlowchartLineParser.TryParseNode(line, out var node))
        {
            chart.AddNode(node);
            return;
        }

        if (MermaidFlowchartLineParser.TryParseLink(line, out var link))
            chart.AddLink(link);
    }

    private static bool TrySubgraph(Flowchart chart, string line)
    {
        if (!line.StartsWith("subgraph ", StringComparison.Ordinal))
            return false;
        var label = line["subgraph ".Length..].Trim();
        chart.AddSubgraph(new Subgraph(label, Direction.TopToBottom));
        return true;
    }
}