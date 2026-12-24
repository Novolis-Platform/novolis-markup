namespace Novolis.Markup.Markdown;

/// <summary>Site helpers for markdown page documents.</summary>
public static class MarkdownSiteDocumentExtensions
{
    /// <summary>Adds a figure that uses a site media path. The site rewrites the path for each page.</summary>
    /// <param name="document">Page document.</param>
    /// <param name="alt">Alternate text.</param>
    /// <param name="sitePath">Site-relative media path, such as <c>calypso/studies/bow.png</c>.</param>
    /// <returns>The same document.</returns>
    public static IMarkdownDocument Figure(this IMarkdownDocument document, string alt, string sitePath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(alt);
        var path = MarkdownSitePaths.NormalizeSitePath(sitePath);
        MarkdownSiteNotes.For(document).Media.Add(path);
        var paragraph = new MarkdownParagraph().WithImage(alt, path);
        return document.With(paragraph);
    }

    /// <summary>Adds a two-column pair, such as a drawing beside a section render.</summary>
    /// <param name="document">Page document.</param>
    /// <param name="leftTitle">Left column title.</param>
    /// <param name="leftSitePath">Left site media path.</param>
    /// <param name="rightTitle">Right column title.</param>
    /// <param name="rightSitePath">Right site media path.</param>
    /// <returns>The same document.</returns>
    public static IMarkdownDocument Pair(
        this IMarkdownDocument document,
        string leftTitle,
        string leftSitePath,
        string rightTitle,
        string rightSitePath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(leftTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(rightTitle);
        var left = MarkdownSitePaths.NormalizeSitePath(leftSitePath);
        var right = MarkdownSitePaths.NormalizeSitePath(rightSitePath);
        var notes = MarkdownSiteNotes.For(document);
        notes.Media.Add(left);
        notes.Media.Add(right);
        var table = new MarkdownTable<string>(
            [leftTitle, rightTitle],
            [[MarkdownSitePaths.ImageMarkdown(leftTitle, left), MarkdownSitePaths.ImageMarkdown(rightTitle, right)]]);
        return document.WithTable(table);
    }

    /// <summary>Records a related site page or section. The site emits the relative link.</summary>
    /// <param name="document">Page document.</param>
    /// <param name="sitePath">Site path of the related page or section, such as <c>calypso/studies</c>.</param>
    /// <returns>The same document.</returns>
    public static IMarkdownDocument Related(this IMarkdownDocument document, string sitePath)
    {
        ArgumentNullException.ThrowIfNull(document);
        MarkdownSiteNotes.For(document).Related.Add(MarkdownSitePaths.NormalizeSitePath(sitePath));
        return document;
    }
}
