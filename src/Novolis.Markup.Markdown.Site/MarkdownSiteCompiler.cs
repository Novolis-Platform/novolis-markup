using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Novolis.Markup.Markdown.Rendering;

namespace Novolis.Markup.Markdown;

internal static class MarkdownSiteCompiler
{
    private static readonly Regex MarkdownUrl = new(@"\]\(([^)]+)\)", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static MarkdownSiteWriteResult Write(MarkdownSite site, string outputDirectory, MarkdownSiteWriteOptions options)
    {
        var output = Path.GetFullPath(outputDirectory);
        ValidateOutputDirectory(output);

        var staging = output + ".site-stage-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        try
        {
            var pages = Flatten(site.Root.Node).ToArray();
            var media = CollectMedia(site, pages);
            CopyMedia(staging, media);

            var markdownFiles = new List<string>();
            var htmlFiles = new List<string>();
            foreach (var page in pages)
            {
                var markdownFile = MarkdownSitePaths.MarkdownFile(page);
                var markdown = CompileMarkdown(site, page);
                WriteUtf8(Path.Combine(staging, markdownFile.Replace('/', Path.DirectorySeparatorChar)), markdown);
                markdownFiles.Add(markdownFile);

                if (!options.WriteHtml)
                    continue;

                var htmlFile = MarkdownSitePaths.HtmlFile(page);
                var html = MarkdownSiteHtml.Render(site, page, markdown, htmlFile, options.Theme);
                WriteUtf8(Path.Combine(staging, htmlFile.Replace('/', Path.DirectorySeparatorChar)), html);
                htmlFiles.Add(htmlFile);
            }

            if (options.WriteManifest)
                WriteManifest(staging, site, pages, media.Keys);

            ReplaceDirectory(output, staging);
            return new MarkdownSiteWriteResult(
                output,
                markdownFiles,
                htmlFiles,
                media.Keys.Order(StringComparer.Ordinal).ToArray());
        }
        catch
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, recursive: true);
            throw;
        }
    }

    internal static string CompileMarkdown(MarkdownSite site, MarkdownSiteNode page)
    {
        var markdownFile = MarkdownSitePaths.MarkdownFile(page);
        var document = new MarkdownDocument();
        document.With(Breadcrumb(page));
        document.WithHeader(page.Title);
        AppendBody(document, page.Document);
        if (page.IsSection)
            AppendChildren(document, page);
        AppendRelated(document, site, page);
        AppendSiblings(document, page);

        var markdown = document.ToString();
        return RewriteMarkdownUrls(markdown, markdownFile, site);
    }

    internal static IEnumerable<MarkdownSiteNode> Flatten(MarkdownSiteNode node)
    {
        yield return node;
        foreach (var child in node.Children)
        {
            foreach (var nested in Flatten(child))
                yield return nested;
        }
    }

    internal static MarkdownSiteNode? Find(MarkdownSite site, string sitePath)
    {
        var normalized = sitePath.Replace('\\', '/').Trim('/');
        if (normalized.Contains("..", StringComparison.Ordinal) || normalized.StartsWith('.'))
            return null;
        if (normalized.EndsWith("/README.md", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^"/README.md".Length];
        else if (normalized.Equals("README.md", StringComparison.OrdinalIgnoreCase))
            normalized = string.Empty;
        else if (normalized.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^3];
        else if (normalized.EndsWith("/index.html", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^"/index.html".Length];
        else if (normalized.Equals("index.html", StringComparison.OrdinalIgnoreCase))
            normalized = string.Empty;
        else if (normalized.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^5];

        return site.Nodes.TryGetValue(normalized, out var node) ? node : null;
    }

    internal static string ResolveHref(MarkdownSite site, string fromFile, string url, bool html)
    {
        if (MarkdownSitePaths.IsExternal(url))
            return url;

        var decoded = Uri.UnescapeDataString(url.Replace('\\', '/'));
        if (site.RegisteredMedia.ContainsKey(decoded) || LooksLikeMedia(decoded) || MediaExists(site, decoded))
            return MarkdownSitePaths.Relative(fromFile, decoded);

        var node = Find(site, decoded);
        if (node is null)
            return url.Replace('\\', '/');

        var target = html ? MarkdownSitePaths.HtmlFile(node) : MarkdownSitePaths.MarkdownFile(node);
        return MarkdownSitePaths.Relative(fromFile, target);
    }

    private static void AppendBody(MarkdownDocument document, IMarkdownDocument body)
    {
        foreach (var section in body)
            document.With(section);
    }

    private static MarkdownParagraph Breadcrumb(MarkdownSiteNode page)
    {
        var paragraph = new MarkdownParagraph();
        var chain = Ancestors(page).ToArray();
        for (var i = 0; i < chain.Length; i++)
        {
            if (i > 0)
                paragraph.WithText(" / ");
            var node = chain[i];
            if (i == chain.Length - 1)
            {
                paragraph.WithText(node.Title);
                continue;
            }

            paragraph.WithText(MarkdownSitePaths.LinkMarkdown(node.Title, MarkdownSitePaths.MarkdownFile(node)));
        }

        return paragraph;
    }

    private static IEnumerable<MarkdownSiteNode> Ancestors(MarkdownSiteNode page)
    {
        var stack = new Stack<MarkdownSiteNode>();
        for (var current = page; current is not null; current = current.Parent?.Node)
            stack.Push(current);
        return stack;
    }

    private static void AppendChildren(MarkdownDocument document, MarkdownSiteNode page)
    {
        if (page.Children.Count == 0)
            return;

        document.WithHeader("Contents", MarkdownHeaderLevel.H2);
        var items = page.Children.Select(child =>
            MarkdownSitePaths.LinkMarkdown(child.Title, MarkdownSitePaths.MarkdownFile(child)));
        document.WithUnorderedList(items);
    }

    private static void AppendRelated(MarkdownDocument document, MarkdownSite site, MarkdownSiteNode page)
    {
        var related = page.Related
            .Concat(MarkdownSiteNotes.TryGet(page.Document)?.Related ?? [])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (related.Length == 0)
            return;

        document.WithHeader("Related", MarkdownHeaderLevel.H2);
        var items = related.Select(path =>
        {
            var node = Find(site, path) ?? throw new InvalidOperationException($"Related site path '{path}' was not found.");
            return MarkdownSitePaths.LinkMarkdown(node.Title, MarkdownSitePaths.MarkdownFile(node));
        });
        document.WithUnorderedList(items);
    }

    private static void AppendSiblings(MarkdownDocument document, MarkdownSiteNode page)
    {
        if (page.Parent is null)
            return;

        var siblings = page.Parent.Children;
        var index = siblings.IndexOf(page);
        var paragraph = new MarkdownParagraph();
        if (index > 0)
        {
            var previous = siblings[index - 1];
            paragraph.WithText(MarkdownSitePaths.LinkMarkdown("Previous: " + previous.Title, MarkdownSitePaths.MarkdownFile(previous)));
            paragraph.WithText(" · ");
        }

        paragraph.WithText(MarkdownSitePaths.LinkMarkdown(page.Parent.Title, MarkdownSitePaths.MarkdownFile(page.Parent.Node)));

        if (index >= 0 && index < siblings.Count - 1)
        {
            var next = siblings[index + 1];
            paragraph.WithText(" · ");
            paragraph.WithText(MarkdownSitePaths.LinkMarkdown("Next: " + next.Title, MarkdownSitePaths.MarkdownFile(next)));
        }

        document.With(paragraph);
    }

    private static string RewriteMarkdownUrls(string markdown, string fromFile, MarkdownSite site)
    {
        return MarkdownUrl.Replace(markdown, match =>
        {
            var url = match.Groups[1].Value;
            var rewritten = ResolveHref(site, fromFile, url, html: false);
            return "](" + rewritten + ")";
        });
    }

    private static Dictionary<string, string> CollectMedia(MarkdownSite site, IReadOnlyList<MarkdownSiteNode> pages)
    {
        var media = new Dictionary<string, string>(site.RegisteredMedia, StringComparer.OrdinalIgnoreCase);
        foreach (var page in pages)
        {
            var notes = MarkdownSiteNotes.TryGet(page.Document);
            if (notes is null)
                continue;
            foreach (var path in notes.Media)
            {
                if (media.ContainsKey(path))
                    continue;
                var source = FindMediaSource(site, path);
                if (source is not null)
                    media[path] = source;
            }
        }

        return media;
    }

    private static string? FindMediaSource(MarkdownSite site, string sitePath)
    {
        foreach (var root in site.MediaRoots)
        {
            var candidate = Path.GetFullPath(Path.Combine(root, sitePath.Replace('/', Path.DirectorySeparatorChar)));
            if (candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static bool MediaExists(MarkdownSite site, string sitePath) =>
        site.RegisteredMedia.ContainsKey(sitePath) || FindMediaSource(site, sitePath) is not null;

    private static bool LooksLikeMedia(string path)
    {
        var extension = Path.GetExtension(path);
        return extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".svg" or ".pdf";
    }

    private static void CopyMedia(string staging, IReadOnlyDictionary<string, string> media)
    {
        foreach (var (sitePath, source) in media)
        {
            var destination = Path.Combine(staging, sitePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination, overwrite: true);
        }
    }

    private static void WriteManifest(
        string staging,
        MarkdownSite site,
        IReadOnlyList<MarkdownSiteNode> pages,
        IEnumerable<string> media)
    {
        var payload = new
        {
            schema = 1,
            title = site.Title,
            pages = pages.Select(page => new
            {
                path = page.SitePath,
                title = page.Title,
                section = page.IsSection,
                markdown = MarkdownSitePaths.MarkdownFile(page),
                html = MarkdownSitePaths.HtmlFile(page),
                related = page.Related
                    .Concat(MarkdownSiteNotes.TryGet(page.Document)?.Related ?? [])
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
            }),
            media = media.Order(StringComparer.Ordinal).ToArray(),
        };
        WriteUtf8(Path.Combine(staging, "site.json"), JsonSerializer.Serialize(payload, JsonOptions));
    }

    private static void ReplaceDirectory(string output, string staging)
    {
        var backup = output + ".prev";
        if (Directory.Exists(backup))
            Directory.Delete(backup, recursive: true);

        if (Directory.Exists(output))
            Directory.Move(output, backup);

        try
        {
            Directory.Move(staging, output);
            if (Directory.Exists(backup))
                Directory.Delete(backup, recursive: true);
        }
        catch
        {
            if (!Directory.Exists(output) && Directory.Exists(backup))
                Directory.Move(backup, output);
            throw;
        }
    }

    private static void ValidateOutputDirectory(string output)
    {
        var root = Path.GetPathRoot(output);
        if (string.Equals(output.TrimEnd(Path.DirectorySeparatorChar), root?.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to replace a drive root.");
        if (File.Exists(output))
            throw new IOException("Output path is a file: " + output);
    }

    private static void WriteUtf8(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
