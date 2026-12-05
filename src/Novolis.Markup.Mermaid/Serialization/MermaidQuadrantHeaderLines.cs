namespace Novolis.Markup.Mermaid;

internal static class MermaidQuadrantHeaderLines
{
    internal static bool TryApply(string line, MermaidQuadrantHeaderState state)
    {
        if (TryTitle(line, state))
            return true;
        if (TryXAxis(line, state))
            return true;
        if (TryYAxis(line, state))
            return true;
        if (TryQuadrant1(line, state))
            return true;
        if (TryQuadrant2(line, state))
            return true;
        if (TryQuadrant3(line, state))
            return true;
        return TryQuadrant4(line, state);
    }

    private static bool TryTitle(string line, MermaidQuadrantHeaderState state)
    {
        if (!line.StartsWith("title ", StringComparison.Ordinal))
            return false;
        state.Title = line["title ".Length..].Trim();
        return true;
    }

    private static bool TryXAxis(string line, MermaidQuadrantHeaderState state)
    {
        if (!line.StartsWith("x-axis ", StringComparison.Ordinal))
            return false;
        state.X = line["x-axis ".Length..].Trim();
        return true;
    }

    private static bool TryYAxis(string line, MermaidQuadrantHeaderState state)
    {
        if (!line.StartsWith("y-axis ", StringComparison.Ordinal))
            return false;
        state.Y = line["y-axis ".Length..].Trim();
        return true;
    }

    private static bool TryQuadrant1(string line, MermaidQuadrantHeaderState state) =>
        TryQuadrantPrefix(line, "quadrant-1 ", v => state.Q1 = v);

    private static bool TryQuadrant2(string line, MermaidQuadrantHeaderState state) =>
        TryQuadrantPrefix(line, "quadrant-2 ", v => state.Q2 = v);

    private static bool TryQuadrant3(string line, MermaidQuadrantHeaderState state) =>
        TryQuadrantPrefix(line, "quadrant-3 ", v => state.Q3 = v);

    private static bool TryQuadrant4(string line, MermaidQuadrantHeaderState state) =>
        TryQuadrantPrefix(line, "quadrant-4 ", v => state.Q4 = v);

    private static bool TryQuadrantPrefix(string line, string prefix, Action<string> assign)
    {
        if (!line.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        assign(line[prefix.Length..].Trim());
        return true;
    }
}