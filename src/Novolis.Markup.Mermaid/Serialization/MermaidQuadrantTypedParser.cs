using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidQuadrantTypedParser
{
    internal static QuadrantChart Parse(IReadOnlyList<string> body)
    {
        var header = new MermaidQuadrantHeaderState();
        var points = new List<(string Name, double X, double Y)>();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (MermaidQuadrantHeaderLines.TryApply(line, header))
                continue;
            TryAddPoint(line, points);
        }

        return MermaidQuadrantChartAssembler.Build(
            header.Title,
            header.X,
            header.Y,
            header.Q1,
            header.Q2,
            header.Q3,
            header.Q4,
            points);
    }

    static void TryAddPoint(string line, List<(string Name, double X, double Y)> points)
    {
        var idx = line.IndexOf(':');
        if (idx <= 0)
            return;
        var name = line[..idx].Trim();
        var nums = Regex.Match(line, @"\[\s*([-\d.]+)\s*,\s*([-\d.]+)\s*\]");
        if (!nums.Success)
            return;
        points.Add((
            name,
            MermaidTypedParseCommon.ParseDouble(nums.Groups[1].Value),
            MermaidTypedParseCommon.ParseDouble(nums.Groups[2].Value)));
    }
}