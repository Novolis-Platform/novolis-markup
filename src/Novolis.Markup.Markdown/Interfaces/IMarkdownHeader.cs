// ReSharper disable CheckNamespace
namespace Novolis.Markup.Markdown;

/// <summary>Represents IMarkdownHeader.</summary>
public interface IMarkdownHeader : IMarkdownSection
{
    /// <summary>Text.</summary>
    string Text { get; }
    /// <summary>Level.</summary>
    
    int Level { get; }

    /// <summary>When false, the heading still prints but is omitted from the PDF outline.</summary>
    bool IncludeInOutline { get; }
}
