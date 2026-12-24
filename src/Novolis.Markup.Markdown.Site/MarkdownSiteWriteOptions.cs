using Novolis.Markup.Markdown.Rendering;

namespace Novolis.Markup.Markdown;

/// <summary>Controls markdown site emission.</summary>
public sealed class MarkdownSiteWriteOptions
{
    /// <summary>HTML theme used for comparable pages. Defaults to <see cref="MarkdownHtmlTheme.GitHubLight"/>.</summary>
    public MarkdownHtmlTheme Theme { get; set; } = MarkdownHtmlTheme.GitHubLight;

    /// <summary>When true, write a comparable HTML page beside each markdown page.</summary>
    public bool WriteHtml { get; set; } = true;

    /// <summary>When true, write <c>site.json</c> with the resolved page graph.</summary>
    public bool WriteManifest { get; set; } = true;
}
