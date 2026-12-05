namespace Novolis.Markup.Mermaid;

internal static class MermaidGanttTypedParser
{
    internal static Gantt Parse(IReadOnlyList<string> body)
    {
        var ctx = new MermaidGanttParseContext();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            MermaidGanttLineApplicator.Apply(ctx, line);
        }

        return ctx.Chart;
    }
}