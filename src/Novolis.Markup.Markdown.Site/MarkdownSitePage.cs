namespace Novolis.Markup.Markdown;

/// <summary>A leaf page in a <see cref="MarkdownSite"/>.</summary>
public sealed class MarkdownSitePage
{
    internal MarkdownSitePage(MarkdownSiteNode node) => Node = node;

    internal MarkdownSiteNode Node { get; }

    /// <summary>Page title.</summary>
    public string Title => Node.Title;

    /// <summary>Site path, such as <c>calypso/studies</c>.</summary>
    public string SitePath => Node.SitePath;

    /// <summary>Page body document.</summary>
    public IMarkdownDocument Document => Node.Document;

    /// <summary>Adds a related page or section by site path.</summary>
    /// <param name="sitePath">Related site path.</param>
    /// <returns>This page.</returns>
    public MarkdownSitePage Related(string sitePath)
    {
        Node.Related.Add(MarkdownSitePaths.NormalizeSitePath(sitePath));
        return this;
    }
}
