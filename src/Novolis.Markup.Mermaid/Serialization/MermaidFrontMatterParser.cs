namespace Novolis.Markup.Mermaid;

internal static class MermaidFrontMatterParser
{
    internal static MermaidFrontMatter Parse(IReadOnlyList<string> yaml)
    {
        string? title = null;
        string? theme = null;
        string? look = null;
        string? layout = null;
        var inConfig = false;
        foreach (var raw in yaml)
        {
            MermaidFrontMatterLineHandler.TryApply(raw, ref inConfig, ref title, ref theme, ref look, ref layout);
        }

        return new MermaidFrontMatter
        {
            Title = title,
            Theme = theme,
            Look = look,
            Layout = layout,
        };
    }

}