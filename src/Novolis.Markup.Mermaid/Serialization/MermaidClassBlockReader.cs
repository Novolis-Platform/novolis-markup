namespace Novolis.Markup.Mermaid;

internal static class MermaidClassBlockReader
{
    internal static ClassNode Read(IReadOnlyList<string> body, ref int index, string headerName)
    {
        var node = new ClassNode(headerName);
        index++;
        while (index < body.Count)
        {
            var inner = body[index].Trim();
            index++;
            if (inner == "}")
            {
                index--;
                break;
            }

            ApplyMember(node, inner);
        }

        return node;
    }

    private static void ApplyMember(ClassNode node, string inner)
    {
        if (inner.StartsWith("<<", StringComparison.Ordinal) && inner.EndsWith(">>", StringComparison.Ordinal))
            node.WithStereotype(inner.Trim('<', '>'));
        else if (!string.IsNullOrWhiteSpace(inner) && !MermaidSourceReader.IsComment(inner))
            node.AddMember(inner);
    }
}