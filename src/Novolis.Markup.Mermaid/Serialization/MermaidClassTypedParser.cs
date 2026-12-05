namespace Novolis.Markup.Mermaid;

internal static class MermaidClassTypedParser
{
    internal static ClassDiagram Parse(IReadOnlyList<string> body)
    {
        var diagram = new ClassDiagram();
        for (var i = 0; i < body.Count; i++)
            ApplyLine(diagram, body, ref i);
        return diagram;
    }

    private static void ApplyLine(ClassDiagram diagram, IReadOnlyList<string> body, ref int i)
    {
        var line = MermaidSourceReader.Meaningful(body[i]);
        if (line is null)
            return;
        if (TryDirection(diagram, line))
            return;
        if (TryClassBlock(diagram, body, ref i, line))
            return;
        if (TrySimpleClass(diagram, line))
            return;
        if (MermaidTypedParseCommon.TryParseClassRelation(line, out var rel))
        {
            diagram.AddRelation(rel);
            return;
        }

        diagram.AddStatement(line);
    }

    private static bool TryDirection(ClassDiagram diagram, string line)
    {
        if (!line.StartsWith("direction ", StringComparison.Ordinal))
            return false;
        diagram.Direction(MermaidTypedParseCommon.ParseDirection(line["direction ".Length..].Trim()));
        return true;
    }

    private static bool TryClassBlock(ClassDiagram diagram, IReadOnlyList<string> body, ref int i, string line)
    {
        if (!line.StartsWith("class ", StringComparison.Ordinal) || !line.Contains('{', StringComparison.Ordinal))
            return false;
        var name = line["class ".Length..].Trim().TrimEnd('{').Trim();
        diagram.AddClass(MermaidClassBlockReader.Read(body, ref i, name));
        return true;
    }

    private static bool TrySimpleClass(ClassDiagram diagram, string line)
    {
        if (!line.StartsWith("class ", StringComparison.Ordinal))
            return false;
        diagram.AddClass(new ClassNode(line["class ".Length..].Trim()));
        return true;
    }
}