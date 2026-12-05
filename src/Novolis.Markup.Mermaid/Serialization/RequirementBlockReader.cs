namespace Novolis.Markup.Mermaid;

internal static class RequirementBlockReader
{
    internal readonly record struct RequirementFields(string Id, string Text, string Risk, string Verify);

    internal static RequirementFields Read(IReadOnlyList<string> body, ref int index, string name)
    {
        var id = name;
        var text = name;
        var risk = string.Empty;
        var verify = string.Empty;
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

            RequirementBlockFieldApplicator.ApplyRequirement(inner, ref id, ref text, ref risk, ref verify);
        }

        return new RequirementFields(id, text, risk, verify);
    }

    internal static string ReadElementType(IReadOnlyList<string> body, ref int index)
    {
        var type = "element";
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

            RequirementBlockFieldApplicator.ApplyElementType(inner, ref type);
        }

        return type;
    }
}