// ReSharper disable CheckNamespace
namespace Novolis.Markup.Markdown;

/// <summary>Represents MarkdownHeader.</summary>
public class MarkdownHeader(string text, int level = 1, bool includeInOutline = true) : IMarkdownHeader
{
    /// <summary>Text.</summary>
    public string Text { get; } = text;

    /// <summary>Level.</summary>
    public int Level { get; } = level;

    /// <inheritdoc />
    public bool IncludeInOutline { get; } = includeInOutline;

    /// <summary>ToString operation.</summary>
    public override string ToString() => $"{new string('#', Level)} {Text}{new string(IMarkdownHeader.NewLine, 1)}";
}
