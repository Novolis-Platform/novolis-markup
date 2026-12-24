namespace Novolis.Markup.Markdown;

/// <summary>Files written by <see cref="MarkdownSite.Write"/>.</summary>
public sealed class MarkdownSiteWriteResult
{
    /// <summary>Creates a write result.</summary>
    /// <param name="outputDirectory">Absolute output directory.</param>
    /// <param name="markdownFiles">Relative markdown paths, using <c>/</c>.</param>
    /// <param name="htmlFiles">Relative HTML paths, using <c>/</c>.</param>
    /// <param name="mediaFiles">Relative media paths, using <c>/</c>.</param>
    public MarkdownSiteWriteResult(
        string outputDirectory,
        IReadOnlyList<string> markdownFiles,
        IReadOnlyList<string> htmlFiles,
        IReadOnlyList<string> mediaFiles)
    {
        OutputDirectory = outputDirectory;
        MarkdownFiles = markdownFiles;
        HtmlFiles = htmlFiles;
        MediaFiles = mediaFiles;
    }

    /// <summary>Absolute output directory.</summary>
    public string OutputDirectory { get; }

    /// <summary>Relative markdown paths, using <c>/</c>.</summary>
    public IReadOnlyList<string> MarkdownFiles { get; }

    /// <summary>Relative HTML paths, using <c>/</c>.</summary>
    public IReadOnlyList<string> HtmlFiles { get; }

    /// <summary>Relative media paths, using <c>/</c>.</summary>
    public IReadOnlyList<string> MediaFiles { get; }
}
