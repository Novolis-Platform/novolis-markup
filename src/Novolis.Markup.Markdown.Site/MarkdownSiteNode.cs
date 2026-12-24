namespace Novolis.Markup.Markdown;

internal sealed class MarkdownSiteNode
{
    public MarkdownSiteNode(MarkdownSite site, MarkdownSiteSection? parent, string slug, string title, bool isSection)
    {
        Site = site;
        Parent = parent;
        Slug = slug;
        Title = title;
        IsSection = isSection;
        SitePath = parent is null
            ? slug
            : MarkdownSitePaths.Combine(parent.SitePath, slug);
    }

    public MarkdownSite Site { get; }

    public MarkdownSiteSection? Parent { get; }

    public MarkdownSiteSection? Section { get; set; }

    public string Slug { get; }

    public string Title { get; }

    public bool IsSection { get; }

    public string SitePath { get; }

    public IMarkdownDocument Document { get; set; } = new MarkdownDocument();

    public List<string> Related { get; } = [];

    public List<MarkdownSiteNode> Children { get; } = [];
}
