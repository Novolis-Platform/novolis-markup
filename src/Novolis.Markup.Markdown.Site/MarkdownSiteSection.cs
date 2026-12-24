namespace Novolis.Markup.Markdown;

/// <summary>A folder section in a <see cref="MarkdownSite"/>.</summary>
public sealed class MarkdownSiteSection
{
    private readonly HashSet<string> _slugs = new(StringComparer.OrdinalIgnoreCase);

    internal MarkdownSiteSection(MarkdownSiteNode node) => Node = node;

    internal MarkdownSiteNode Node { get; }

    internal List<MarkdownSiteNode> Children => Node.Children;

    /// <summary>Section title.</summary>
    public string Title => Node.Title;

    /// <summary>Site path. The root section uses an empty path.</summary>
    public string SitePath => Node.SitePath;

    /// <summary>Sets the section index body from a markdown document.</summary>
    /// <param name="document">Index body.</param>
    /// <returns>This section.</returns>
    public MarkdownSiteSection Index(IMarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Node.Document = document;
        return this;
    }

    /// <summary>Sets the section index body from a factory expression.</summary>
    /// <param name="configure">Builds the index document.</param>
    /// <returns>This section.</returns>
    public MarkdownSiteSection Index(Action<IMarkdownDocument> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var document = new MarkdownDocument();
        configure(document);
        return Index(document);
    }

    /// <summary>Sets the section index body from a factory expression that returns the document.</summary>
    /// <param name="configure">Builds the index document.</param>
    /// <returns>This section.</returns>
    public MarkdownSiteSection Index(Func<IMarkdownDocument, IMarkdownDocument> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        return Index(configure(new MarkdownDocument()) ?? throw new InvalidOperationException("Index factory returned null."));
    }

    /// <summary>Adds a child section.</summary>
    /// <param name="slug">Folder slug.</param>
    /// <param name="title">Section title.</param>
    /// <returns>The child section.</returns>
    public MarkdownSiteSection Section(string slug, string title) =>
        Section(slug, title, configure: null);

    /// <summary>Adds a child section and configures it.</summary>
    /// <param name="slug">Folder slug.</param>
    /// <param name="title">Section title.</param>
    /// <param name="configure">Optional section factory.</param>
    /// <returns>The child section.</returns>
    public MarkdownSiteSection Section(string slug, string title, Action<MarkdownSiteSection>? configure)
    {
        var section = AddSection(slug, title);
        configure?.Invoke(section);
        return section;
    }

    /// <summary>Adds a child page from a markdown document.</summary>
    /// <param name="slug">Page slug.</param>
    /// <param name="title">Page title.</param>
    /// <param name="document">Page body.</param>
    /// <returns>The page.</returns>
    public MarkdownSitePage Page(string slug, string title, IMarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AddPage(slug, title, document);
    }

    /// <summary>Adds a child page from a factory expression.</summary>
    /// <param name="slug">Page slug.</param>
    /// <param name="title">Page title.</param>
    /// <param name="configure">Builds the page body.</param>
    /// <returns>The page.</returns>
    public MarkdownSitePage Page(string slug, string title, Action<IMarkdownDocument> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var document = new MarkdownDocument();
        configure(document);
        return AddPage(slug, title, document);
    }

    /// <summary>Adds a child page from a factory expression that returns the document.</summary>
    /// <param name="slug">Page slug.</param>
    /// <param name="title">Page title.</param>
    /// <param name="configure">Builds the page body.</param>
    /// <returns>The page.</returns>
    public MarkdownSitePage Page(string slug, string title, Func<IMarkdownDocument, IMarkdownDocument> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var document = configure(new MarkdownDocument()) ?? throw new InvalidOperationException("Page factory returned null.");
        return AddPage(slug, title, document);
    }

    /// <summary>Adds a related link on the section index.</summary>
    /// <param name="sitePath">Related site path.</param>
    /// <returns>This section.</returns>
    public MarkdownSiteSection Related(string sitePath)
    {
        Node.Related.Add(MarkdownSitePaths.NormalizeSitePath(sitePath));
        return this;
    }

    private MarkdownSiteSection AddSection(string slug, string title)
    {
        var node = CreateChild(slug, title, isSection: true);
        var section = new MarkdownSiteSection(node);
        node.Section = section;
        Node.Children.Add(node);
        return section;
    }

    private MarkdownSitePage AddPage(string slug, string title, IMarkdownDocument document)
    {
        var node = CreateChild(slug, title, isSection: false);
        node.Document = document;
        Node.Children.Add(node);
        return new MarkdownSitePage(node);
    }

    private MarkdownSiteNode CreateChild(string slug, string title, bool isSection)
    {
        MarkdownSite.ValidateSlug(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (!_slugs.Add(slug))
            throw new InvalidOperationException($"Duplicate site slug '{slug}' under '{SitePath}'.");

        var node = new MarkdownSiteNode(Node.Site, this, slug, title, isSection);
        Node.Site.Register(node);
        return node;
    }
}
