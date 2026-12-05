namespace Novolis.Markup.Mermaid;

internal static class MermaidIndentedRows
{
    internal static List<(int Indent, string Text)> FromBody(IReadOnlyList<string> body)
    {
        var rows = new List<(int Indent, string Text)>();
        foreach (var raw in body)
        {
            if (string.IsNullOrWhiteSpace(raw) || MermaidSourceReader.IsComment(raw))
                continue;
            rows.Add((MermaidSourceReader.Indent(raw), raw.Trim()));
        }

        return rows;
    }
}