using System.Diagnostics.CodeAnalysis;

namespace Novolis.Markup.Mermaid;

/// <summary>Splits Mermaid source into optional YAML front matter, header token, and body lines.</summary>
public static class MermaidSourceReader
{
    /// <summary>Reads front matter, the first diagram header, and remaining body lines.</summary>
    public static bool TryRead(
        string source,
        out MermaidFrontMatter frontMatter,
        [NotNullWhen(true)] out string? header,
        out IReadOnlyList<string> bodyLines)
    {
        frontMatter = new MermaidFrontMatter();
        header = null;
        bodyLines = [];

        if (string.IsNullOrWhiteSpace(source))
            return false;

        var lines = source.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var index = 0;
        while (index < lines.Length && string.IsNullOrWhiteSpace(lines[index]))
            index++;

        if (!MermaidSourceBodyReader.TryReadFrontMatterBlock(lines, ref index, out frontMatter))
            return false;

        return MermaidSourceBodyReader.TryReadHeaderAndBody(lines, ref index, out header, out bodyLines);
    }

    /// <summary>True when the line is a Mermaid <c>%%</c> comment.</summary>
    public static bool IsComment(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.StartsWith("%%", StringComparison.Ordinal);
    }

    /// <summary>Trims a body line and drops comments / blanks. Returns <see langword="null"/> when the line should be ignored.</summary>
    public static string? Meaningful(string line)
    {
        if (IsComment(line))
            return null;
        var trimmed = line.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    /// <summary>Leading space count (tabs count as four spaces).</summary>
    public static int Indent(string line)
    {
        var n = 0;
        foreach (var c in line)
        {
            if (c == ' ')
                n++;
            else if (c == '\t')
                n += 4;
            else
                break;
        }

        return n;
    }

}
