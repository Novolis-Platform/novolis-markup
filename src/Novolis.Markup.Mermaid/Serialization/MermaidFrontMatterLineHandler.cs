namespace Novolis.Markup.Mermaid;

internal static class MermaidFrontMatterLineHandler
{
    internal static bool TryApply(
        string raw,
        ref bool inConfig,
        ref string? title,
        ref string? theme,
        ref string? look,
        ref string? layout)
    {
        var line = raw.TrimEnd();
        if (IsSkippable(line))
            return true;

        var trimmed = line.Trim();
        UpdateConfigScope(line, ref inConfig);
        if (TryTitle(trimmed, ref title))
            return true;
        if (!inConfig)
            return true;

        TryConfigKeys(trimmed, ref theme, ref look, ref layout);
        return true;
    }

    private static bool IsSkippable(string line) =>
        string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#');

    private static void UpdateConfigScope(string line, ref bool inConfig)
    {
        var trimmed = line.Trim();
        if (trimmed.Equals("config:", StringComparison.OrdinalIgnoreCase))
        {
            inConfig = true;
            return;
        }

        if (!trimmed.Contains(':'))
            return;

        // Nested keys stay inside config. A new top-level key leaves it.
        // Indent is only visible before Trim.
        if (!line.StartsWith(' ') && !line.StartsWith('\t'))
            inConfig = false;
    }

    private static bool TryTitle(string trimmed, ref string? title)
    {
        if (!MermaidYamlKeyValue.TryGet(trimmed, "title", out var titleValue))
            return false;
        title = MermaidYamlKeyValue.Unquote(titleValue);
        return true;
    }

    private static void TryConfigKeys(string trimmed, ref string? theme, ref string? look, ref string? layout)
    {
        if (MermaidYamlKeyValue.TryGet(trimmed, "theme", out var themeValue))
            theme = MermaidYamlKeyValue.Unquote(themeValue);
        else if (MermaidYamlKeyValue.TryGet(trimmed, "look", out var lookValue))
            look = MermaidYamlKeyValue.Unquote(lookValue);
        else if (MermaidYamlKeyValue.TryGet(trimmed, "layout", out var layoutValue))
            layout = MermaidYamlKeyValue.Unquote(layoutValue);
    }
}