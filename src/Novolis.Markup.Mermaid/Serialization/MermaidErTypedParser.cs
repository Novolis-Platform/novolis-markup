using System.Globalization;
using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidErTypedParser
{
    internal static ErDiagram Parse(IReadOnlyList<string> body)
    {
        var diagram = new ErDiagram();
        for (var i = 0; i < body.Count; i++)
            ApplyLine(diagram, body, ref i);
        return diagram;
    }

    private static void ApplyLine(ErDiagram diagram, IReadOnlyList<string> body, ref int i)
    {
        var line = MermaidSourceReader.Meaningful(body[i]);
        if (line is null)
            return;
        if (TryEntityBlock(diagram, body, ref i, line))
            return;
        if (TryRelationship(diagram, line))
            return;
        if (!line.Contains("--", StringComparison.Ordinal) && !line.Contains("..", StringComparison.Ordinal))
            diagram.AddEntity(new ErEntity(line));
    }

    private static bool TryEntityBlock(ErDiagram diagram, IReadOnlyList<string> body, ref int i, string line)
    {
        if (!line.Contains('{', StringComparison.Ordinal)
            || line.Contains("--", StringComparison.Ordinal)
            || line.Contains("..", StringComparison.Ordinal))
            return false;

        var name = line.Trim().TrimEnd('{').Trim();
        diagram.AddEntity(MermaidErEntityBlockReader.Read(body, ref i, name));
        return true;
    }

    private static bool TryRelationship(ErDiagram diagram, string line)
    {
        var relMatch = Regex.Match(line, @"^(\S+)\s+(\S+?)(--|\.\.)(\S+)\s+(\S+)\s*:\s*(.+)$");
        if (!relMatch.Success)
            return false;

        diagram.AddRelationship(new ErRelationship(
            relMatch.Groups[1].Value,
            relMatch.Groups[2].Value,
            relMatch.Groups[4].Value,
            relMatch.Groups[5].Value,
            relMatch.Groups[6].Value.Trim(),
            identifying: relMatch.Groups[3].Value == "--"));
        return true;
    }
}