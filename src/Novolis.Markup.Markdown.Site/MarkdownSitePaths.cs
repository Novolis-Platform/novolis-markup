using System.Text;

namespace Novolis.Markup.Markdown;

internal static class MarkdownSitePaths
{
    public static string NormalizeSitePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var trimmed = path.Replace('\\', '/').Trim();
        if (trimmed.StartsWith('/') || trimmed.Contains("://", StringComparison.Ordinal) || Path.IsPathRooted(path))
            throw new ArgumentException("Site paths must be relative and use site roots, not absolute or URL paths.", nameof(path));

        var parts = trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(static part => part is "." or ".."))
            throw new ArgumentException("Site paths cannot contain '.' or '..'.", nameof(path));

        return string.Join('/', parts);
    }

    public static string Combine(string parent, string slug) =>
        string.IsNullOrEmpty(parent) ? slug : parent + "/" + slug;

    public static string MarkdownFile(MarkdownSiteNode node) =>
        node.IsSection
            ? (string.IsNullOrEmpty(node.SitePath) ? "README.md" : node.SitePath + "/README.md")
            : node.SitePath + ".md";

    public static string HtmlFile(MarkdownSiteNode node) =>
        node.IsSection
            ? (string.IsNullOrEmpty(node.SitePath) ? "index.html" : node.SitePath + "/index.html")
            : node.SitePath + ".html";

    public static string Relative(string fromFile, string toFile)
    {
        var fromDir = Path.GetDirectoryName(fromFile.Replace('/', Path.DirectorySeparatorChar));
        var relative = Path.GetRelativePath(
            string.IsNullOrEmpty(fromDir) ? "." : fromDir,
            toFile.Replace('/', Path.DirectorySeparatorChar));
        return EncodeRelative(relative.Replace('\\', '/'));
    }

    public static string EncodeRelative(string relative)
    {
        var parts = relative.Split('/');
        var encoded = new StringBuilder();
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0)
                encoded.Append('/');
            var part = parts[i];
            encoded.Append(part is "." or ".." ? part : Uri.EscapeDataString(part));
        }

        return encoded.ToString();
    }

    public static string ImageMarkdown(string alt, string sitePath) =>
        "![" + alt.Replace("]", "\\]", StringComparison.Ordinal) + "](" + sitePath + ")";

    public static string LinkMarkdown(string text, string href) =>
        "[" + text.Replace("]", "\\]", StringComparison.Ordinal) + "](" + href + ")";

    public static bool IsExternal(string url) =>
        url.StartsWith('#') ||
        url.Contains("://", StringComparison.Ordinal) ||
        url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("data:", StringComparison.OrdinalIgnoreCase);
}
