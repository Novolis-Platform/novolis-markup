using System.Text.RegularExpressions;

namespace Novolis.Markup.Markdown;

/// <summary>Factory for a markdown site with derived navigation and comparable HTML.</summary>
public sealed class MarkdownSite
{
    private static readonly Regex SlugPattern = new("^[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private readonly Dictionary<string, MarkdownSiteNode> _nodes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _media = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _mediaRoots = [];

    private MarkdownSite(string title)
    {
        Title = title;
        var rootNode = new MarkdownSiteNode(this, parent: null, slug: string.Empty, title, isSection: true);
        Root = new MarkdownSiteSection(rootNode);
        rootNode.Section = Root;
        _nodes[string.Empty] = rootNode;
    }

    /// <summary>Site title.</summary>
    public string Title { get; }

    /// <summary>Root section. Its markdown index is <c>README.md</c>.</summary>
    public MarkdownSiteSection Root { get; }

    /// <summary>Creates a site with the given title.</summary>
    /// <param name="title">Site title.</param>
    /// <returns>The site factory.</returns>
    public static MarkdownSite Create(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return new MarkdownSite(title);
    }

    /// <summary>Adds a root child section.</summary>
    /// <param name="slug">Folder slug.</param>
    /// <param name="title">Section title.</param>
    /// <returns>The section.</returns>
    public MarkdownSiteSection Section(string slug, string title) => Root.Section(slug, title);

    /// <summary>Adds a root child section and configures it.</summary>
    /// <param name="slug">Folder slug.</param>
    /// <param name="title">Section title.</param>
    /// <param name="configure">Section factory.</param>
    /// <returns>The section.</returns>
    public MarkdownSiteSection Section(string slug, string title, Action<MarkdownSiteSection> configure) =>
        Root.Section(slug, title, configure);

    /// <summary>Adds a root page from a markdown document.</summary>
    /// <param name="slug">Page slug.</param>
    /// <param name="title">Page title.</param>
    /// <param name="document">Page body.</param>
    /// <returns>The page.</returns>
    public MarkdownSitePage Page(string slug, string title, IMarkdownDocument document) =>
        Root.Page(slug, title, document);

    /// <summary>Adds a root page from a factory expression.</summary>
    /// <param name="slug">Page slug.</param>
    /// <param name="title">Page title.</param>
    /// <param name="configure">Builds the page body.</param>
    /// <returns>The page.</returns>
    public MarkdownSitePage Page(string slug, string title, Action<IMarkdownDocument> configure) =>
        Root.Page(slug, title, configure);

    /// <summary>Adds a root page from a factory expression that returns the document.</summary>
    /// <param name="slug">Page slug.</param>
    /// <param name="title">Page title.</param>
    /// <param name="configure">Builds the page body.</param>
    /// <returns>The page.</returns>
    public MarkdownSitePage Page(string slug, string title, Func<IMarkdownDocument, IMarkdownDocument> configure) =>
        Root.Page(slug, title, configure);

    /// <summary>Sets the root index body.</summary>
    /// <param name="document">Index body.</param>
    /// <returns>This site.</returns>
    public MarkdownSite Index(IMarkdownDocument document)
    {
        Root.Index(document);
        return this;
    }

    /// <summary>Sets the root index body from a factory expression.</summary>
    /// <param name="configure">Builds the index document.</param>
    /// <returns>This site.</returns>
    public MarkdownSite Index(Action<IMarkdownDocument> configure)
    {
        Root.Index(configure);
        return this;
    }

    /// <summary>Registers a media file to copy into the site.</summary>
    /// <param name="sitePath">Site-relative destination, such as <c>calypso/studies/bow.png</c>.</param>
    /// <param name="sourcePath">Existing source file.</param>
    /// <returns>This site.</returns>
    public MarkdownSite Media(string sitePath, string sourcePath)
    {
        var path = MarkdownSitePaths.NormalizeSitePath(sitePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Media source was not found.", sourcePath);
        _media[path] = Path.GetFullPath(sourcePath);
        return this;
    }

    /// <summary>Adds a directory used to resolve referenced site media paths.</summary>
    /// <param name="directory">Existing media root.</param>
    /// <returns>This site.</returns>
    public MarkdownSite MediaRoot(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        var full = Path.GetFullPath(directory);
        if (!Directory.Exists(full))
            throw new DirectoryNotFoundException(full);
        _mediaRoots.Add(full);
        return this;
    }

    /// <summary>Writes the site, replacing any previous emit in <paramref name="outputDirectory"/>.</summary>
    /// <param name="outputDirectory">Destination directory.</param>
    /// <param name="options">Optional emit options.</param>
    /// <returns>The write result.</returns>
    public MarkdownSiteWriteResult Write(string outputDirectory, MarkdownSiteWriteOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        options ??= new MarkdownSiteWriteOptions();
        return MarkdownSiteCompiler.Write(this, outputDirectory, options);
    }

    internal IReadOnlyDictionary<string, MarkdownSiteNode> Nodes => _nodes;

    internal IReadOnlyDictionary<string, string> RegisteredMedia => _media;

    internal IReadOnlyList<string> MediaRoots => _mediaRoots;

    internal void Register(MarkdownSiteNode node)
    {
        if (!_nodes.TryAdd(node.SitePath, node))
            throw new InvalidOperationException($"Duplicate site path '{node.SitePath}'.");
    }

    internal static void ValidateSlug(string slug)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        if (!SlugPattern.IsMatch(slug))
            throw new ArgumentException("Site slugs must be a single path segment of letters, digits, '.', '_' or '-'.", nameof(slug));
    }
}
