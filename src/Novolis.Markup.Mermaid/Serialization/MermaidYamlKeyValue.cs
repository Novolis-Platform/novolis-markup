namespace Novolis.Markup.Mermaid;

internal static class MermaidYamlKeyValue
{
    internal static bool TryGet(string trimmed, string key, out string value)
    {
        value = string.Empty;
        var prefix = key + ":";
        if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return false;
        value = trimmed[prefix.Length..].Trim();
        return value.Length > 0;
    }

    internal static string Unquote(string value)
    {
        if (value.Length >= 2 && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
            return value[1..^1];
        return value;
    }
}