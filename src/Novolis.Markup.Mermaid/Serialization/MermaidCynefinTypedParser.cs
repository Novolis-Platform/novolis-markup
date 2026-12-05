using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidCynefinTypedParser
{
    internal static CynefinDiagram Parse(IReadOnlyList<string> body)
    {
        string? title = null;
        CynefinDomain? current = null;
        var diagram = new CynefinDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (TryTitle(ref title, ref diagram, line))
                continue;
            if (TryDomain(ref current, line))
                continue;
            if (TryTransition(ref current, diagram, line))
                continue;
            if (current is { } d)
                diagram.AddItem(d, MermaidTypedParseCommon.Unquote(line));
        }

        return diagram;
    }

    private static bool TryTitle(ref string? title, ref CynefinDiagram diagram, string line)
    {
        if (!line.StartsWith("title ", StringComparison.Ordinal))
            return false;
        title = line["title ".Length..].Trim();
        diagram = new CynefinDiagram(title);
        return true;
    }

    private static bool TryDomain(ref CynefinDomain? current, string line)
    {
        if (!CynefinDiagram.TryParseDomain(line, out var domain))
            return false;
        current = domain;
        return true;
    }

    private static bool TryTransition(ref CynefinDomain? current, CynefinDiagram diagram, string line)
    {
        var trans = Regex.Match(line, @"^(\w+)\s+-->\s+(\w+)(?:\s*:\s*""?(.*?)""?)?$");
        if (!trans.Success)
            return false;
        if (!CynefinDiagram.TryParseDomain(trans.Groups[1].Value, out var from)
            || !CynefinDiagram.TryParseDomain(trans.Groups[2].Value, out var to))
            return false;

        diagram.Transition(from, to, string.IsNullOrWhiteSpace(trans.Groups[3].Value) ? null : trans.Groups[3].Value);
        current = null;
        return true;
    }
}