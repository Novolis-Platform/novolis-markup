namespace Novolis.Markup.Mermaid;

internal static class MermaidClassRelationParser
{
    internal static bool TryParse(string line, out ClassRelation relation)
    {
        relation = null!;
        var tokens = new (string Token, ClassRelationType Type)[]
        {
            ("<|--", ClassRelationType.Inheritance),
            ("*--", ClassRelationType.Composition),
            ("o--", ClassRelationType.Aggregation),
            ("-->", ClassRelationType.Association),
            ("..|>", ClassRelationType.Realization),
            ("..>", ClassRelationType.Dependency),
            ("--", ClassRelationType.Link),
        };
        foreach (var (token, type) in tokens)
        {
            if (TryMatch(line, token, type, out relation))
                return true;
        }

        return false;
    }

    private static bool TryMatch(string line, string token, ClassRelationType type, out ClassRelation relation)
    {
        relation = null!;
        var idx = line.IndexOf(token, StringComparison.Ordinal);
        if (idx <= 0)
            return false;

        var from = line[..idx].Trim();
        var rest = line[(idx + token.Length)..].Trim();
        var (to, label) = SplitLabel(rest);
        relation = new ClassRelation(from, to, type, label);
        return true;
    }

    private static (string To, string? Label) SplitLabel(string rest)
    {
        var colon = rest.IndexOf(" : ", StringComparison.Ordinal);
        if (colon <= 0)
            return (rest, null);
        return (rest[..colon].Trim(), rest[(colon + 3)..].Trim());
    }
}