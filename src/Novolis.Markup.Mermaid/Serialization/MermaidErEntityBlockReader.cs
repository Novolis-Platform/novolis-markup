namespace Novolis.Markup.Mermaid;

internal static class MermaidErEntityBlockReader
{
    internal static ErEntity Read(IReadOnlyList<string> body, ref int index, string name)
    {
        var entity = new ErEntity(name);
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

            if (!string.IsNullOrWhiteSpace(inner) && !MermaidSourceReader.IsComment(inner))
                entity.AddAttribute(inner);
        }

        return entity;
    }
}