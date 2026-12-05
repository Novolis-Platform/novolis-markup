namespace Novolis.Markup.Mermaid;

internal static class RequirementBlockFieldApplicator
{
    internal static void ApplyRequirement(string inner, ref string id, ref string text, ref string risk, ref string verify)
    {
        if (inner.StartsWith("id:", StringComparison.Ordinal))
            id = inner[3..].Trim();
        else if (inner.StartsWith("text:", StringComparison.Ordinal))
            text = inner[5..].Trim();
        else if (inner.StartsWith("risk:", StringComparison.Ordinal))
            risk = inner[5..].Trim();
        else if (inner.StartsWith("verifymethod:", StringComparison.Ordinal))
            verify = inner["verifymethod:".Length..].Trim();
    }

    internal static void ApplyElementType(string inner, ref string type)
    {
        if (inner.StartsWith("type:", StringComparison.Ordinal))
            type = inner[5..].Trim();
    }
}