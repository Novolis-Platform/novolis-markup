using System.Diagnostics.CodeAnalysis;

namespace Novolis.Markup.Mermaid;

internal static class MermaidSourceBodyReader
{
    internal static bool TryReadHeaderAndBody(
        string[] lines,
        ref int index,
        [NotNullWhen(true)] out string? header,
        out IReadOnlyList<string> bodyLines)
    {
        header = null;
        bodyLines = [];
        while (index < lines.Length)
        {
            var line = lines[index];
            if (string.IsNullOrWhiteSpace(line) || MermaidSourceReader.IsComment(line))
            {
                index++;
                continue;
            }

            header = line.Trim();
            index++;
            break;
        }

        if (header is null)
            return false;

        var body = new List<string>();
        while (index < lines.Length)
        {
            body.Add(lines[index]);
            index++;
        }

        bodyLines = body;
        return true;
    }

    internal static bool TryReadFrontMatterBlock(
        string[] lines,
        ref int index,
        out MermaidFrontMatter frontMatter)
    {
        frontMatter = new MermaidFrontMatter();
        if (index >= lines.Length || lines[index].Trim() != "---")
            return true;

        index++;
        var yaml = new List<string>();
        while (index < lines.Length && lines[index].Trim() != "---")
        {
            yaml.Add(lines[index]);
            index++;
        }

        if (index >= lines.Length)
            return false;

        index++;
        frontMatter = MermaidFrontMatterParser.Parse(yaml);
        return true;
    }
}