using System.Text.RegularExpressions;
using Novolis.Markup.Markdown.Rendering;

namespace Novolis.Markup.Markdown;

internal static class MarkdownSiteHtml
{
    private static readonly Regex HtmlUrl = new(
        "(href|src)=\"([^\"]+)\"",
        RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private const string SiteCss = """
        .markdown-site { display: grid; grid-template-columns: minmax(12rem, 18rem) 1fr; gap: 2rem; }
        .markdown-site nav { font-size: 0.95rem; }
        .markdown-site nav a { display: block; margin: 0.2rem 0; }
        .markdown-site table img { max-width: 100%; height: auto; }
        @media (max-width: 800px) { .markdown-site { grid-template-columns: 1fr; } }
        """;

    public static string Render(
        MarkdownSite site,
        MarkdownSiteNode page,
        string markdown,
        string htmlFile,
        MarkdownHtmlTheme theme)
    {
        var body = NovolisMarkdownRenderer.ToHtml(markdown);
        body = PromoteMediaLinks(body);
        body = RewriteHtmlUrls(body, htmlFile);
        var chrome = BuildChrome(site, page, htmlFile) + "<article class=\"markdown-body\">" + body + "</article>";
        var wrapped = MarkdownHtmlDocument.Wrap(
            "<div class=\"markdown-site\">" + chrome + "</div>",
            theme,
            page.Title + " · " + site.Title);
        return wrapped.Replace("</style>", SiteCss + "</style>", StringComparison.Ordinal);
    }

    private static string BuildChrome(MarkdownSite site, MarkdownSiteNode page, string htmlFile)
    {
        var nav = new System.Text.StringBuilder();
        nav.Append("<nav aria-label=\"Site\">");
        nav.Append("<p><a href=\"").Append(MarkdownSitePaths.Relative(htmlFile, "index.html")).Append("\">")
            .Append(System.Net.WebUtility.HtmlEncode(site.Title)).Append("</a></p>");
        AppendNav(nav, site.Root.Node, htmlFile);
        nav.Append("</nav>");
        return nav.ToString();
    }

    private static void AppendNav(System.Text.StringBuilder nav, MarkdownSiteNode node, string htmlFile)
    {
        foreach (var child in node.Children)
        {
            nav.Append("<a href=\"")
                .Append(MarkdownSitePaths.Relative(htmlFile, MarkdownSitePaths.HtmlFile(child)))
                .Append("\">")
                .Append(System.Net.WebUtility.HtmlEncode(child.Title))
                .Append("</a>");
            if (child.IsSection)
                AppendNav(nav, child, htmlFile);
        }
    }

    private static string PromoteMediaLinks(string html)
    {
        return Regex.Replace(
            html,
            "<a href=\"([^\"]+)\"[^>]*>([^<]*)</a>",
            match =>
            {
                var href = match.Groups[1].Value;
                if (!LooksLikeImage(href))
                    return match.Value;
                var alt = match.Groups[2].Value;
                return "<img src=\"" + href + "\" alt=\"" + alt + "\">";
            },
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }

    private static bool LooksLikeImage(string href)
    {
        var path = href.Split('?', '#')[0];
        return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);
    }

    private static string RewriteHtmlUrls(string html, string fromFile)
    {
        return HtmlUrl.Replace(html, match =>
        {
            var attribute = match.Groups[1].Value;
            var url = match.Groups[2].Value;
            if (MarkdownSitePaths.IsExternal(url))
                return match.Value;

            var rewritten = url.Replace('\\', '/');
            if (attribute.Equals("href", StringComparison.OrdinalIgnoreCase))
                rewritten = ToHtmlHref(rewritten);
            return attribute + "=\"" + rewritten + "\"";
        });
    }

    private static string ToHtmlHref(string href)
    {
        if (href.Equals("README.md", StringComparison.OrdinalIgnoreCase))
            return "index.html";
        if (href.EndsWith("/README.md", StringComparison.OrdinalIgnoreCase))
            return href[..^"README.md".Length] + "index.html";
        if (href.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            return href[..^3] + ".html";
        return href;
    }
}
