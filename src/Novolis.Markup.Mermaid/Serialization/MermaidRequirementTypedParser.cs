using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidRequirementTypedParser
{
    internal static RequirementDiagram Parse(IReadOnlyList<string> body)
    {
        var diagram = new RequirementDiagram();
        for (var i = 0; i < body.Count; i++)
        {
            var line = MermaidSourceReader.Meaningful(body[i]);
            if (line is null)
                continue;
            if (TryConsumeRequirement(body, ref i, line, diagram))
                continue;
            if (TryConsumeElement(body, ref i, line, diagram))
                continue;
            TryConsumeRelation(line, diagram);
        }

        return diagram;
    }

    static bool TryConsumeRequirement(
        IReadOnlyList<string> body,
        ref int index,
        string line,
        RequirementDiagram diagram)
    {
        if (!line.StartsWith("requirement ", StringComparison.Ordinal)
            || !line.Contains('{', StringComparison.Ordinal))
            return false;

        var name = line["requirement ".Length..].Trim().TrimEnd('{').Trim();
        var fields = RequirementBlockReader.Read(body, ref index, name);
        diagram.AddRequirement(new RequirementNode(
            name,
            fields.Id,
            fields.Text,
            MermaidTypedParseCommon.EmptyToNull(fields.Risk),
            MermaidTypedParseCommon.EmptyToNull(fields.Verify)));
        return true;
    }

    static bool TryConsumeElement(
        IReadOnlyList<string> body,
        ref int index,
        string line,
        RequirementDiagram diagram)
    {
        if (!line.StartsWith("element ", StringComparison.Ordinal))
            return false;

        var id = line["element ".Length..].Trim().TrimEnd('{').Trim();
        var elementType = RequirementBlockReader.ReadElementType(body, ref index);
        diagram.AddElement(new RequirementElement(id, elementType));
        return true;
    }

    static void TryConsumeRelation(string line, RequirementDiagram diagram)
    {
        var rel = Regex.Match(line, @"^(\S+)\s+-\s+(\w+)\s+->\s+(\S+)$");
        if (!rel.Success
            || !Enum.TryParse<RequirementRelationType>(rel.Groups[2].Value, ignoreCase: true, out var kind))
            return;

        diagram.AddRelation(new RequirementRelation(rel.Groups[1].Value, kind, rel.Groups[3].Value));
    }
}