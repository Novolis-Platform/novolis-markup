namespace Novolis.Markup.Mermaid;

internal static class MermaidGanttLineApplicator
{
    internal static void Apply(MermaidGanttParseContext ctx, string line)
    {
        if (TryTitle(ctx, line))
            return;
        if (TryDirective(ctx, line))
            return;
        if (TrySection(ctx, line))
            return;
        TryTask(ctx, line);
    }

    private static bool TryTitle(MermaidGanttParseContext ctx, string line)
    {
        if (!line.StartsWith("title ", StringComparison.Ordinal))
            return false;
        ctx.Title = line["title ".Length..].Trim();
        ctx.Chart = new Gantt(ctx.Title);
        return true;
    }

    private static bool TryDirective(MermaidGanttParseContext ctx, string line)
    {
        if (line.StartsWith("dateFormat ", StringComparison.Ordinal))
        {
            ctx.Chart.WithDateFormat(line["dateFormat ".Length..].Trim());
            return true;
        }

        if (line.StartsWith("excludes ", StringComparison.Ordinal))
        {
            ctx.Chart.Excludes(line["excludes ".Length..].Trim());
            return true;
        }

        if (line.StartsWith("axisFormat ", StringComparison.Ordinal))
        {
            ctx.Chart.AxisFormat(line["axisFormat ".Length..].Trim());
            return true;
        }

        if (line.StartsWith("tickInterval ", StringComparison.Ordinal))
        {
            ctx.Chart.TickInterval(line["tickInterval ".Length..].Trim());
            return true;
        }

        if (line.StartsWith("todayMarker ", StringComparison.Ordinal))
        {
            ctx.Chart.TodayMarker(line["todayMarker ".Length..].Trim());
            return true;
        }

        return false;
    }

    private static bool TrySection(MermaidGanttParseContext ctx, string line)
    {
        if (!line.StartsWith("section ", StringComparison.Ordinal))
            return false;
        ctx.Section = new GanttSection(line["section ".Length..].Trim());
        ctx.Chart.AddSection(ctx.Section);
        return true;
    }

    private static void TryTask(MermaidGanttParseContext ctx, string line)
    {
        var split = line.Split(':', 2);
        if (split.Length != 2 || ctx.Section is null)
            return;

        var fields = split[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 3)
            return;

        ctx.Section.AddTask(
            split[0].Trim(),
            fields[^3],
            fields[^2],
            fields[^1],
            fields.Length > 3 ? fields[..^3] : []);
    }
}