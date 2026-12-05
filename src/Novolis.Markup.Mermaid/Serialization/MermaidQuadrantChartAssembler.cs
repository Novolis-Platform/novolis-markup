namespace Novolis.Markup.Mermaid;

internal static class MermaidQuadrantChartAssembler
{
    internal static QuadrantChart Build(
        string title,
        string? x,
        string? y,
        string? q1,
        string? q2,
        string? q3,
        string? q4,
        IReadOnlyList<(string Name, double X, double Y)> points)
    {
        var chart = new QuadrantChart(title);
        if (x is not null && y is not null)
            chart.WithAxes(x, y);
        if (q1 is not null && q2 is not null && q3 is not null && q4 is not null)
            chart.WithQuadrants(q1, q2, q3, q4);
        foreach (var p in points)
            chart.AddPoint(p.Name, p.X, p.Y);
        return chart;
    }
}