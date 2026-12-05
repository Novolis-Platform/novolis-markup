namespace Novolis.Markup.Mermaid;

internal static class ShapeUnwrapParser
{
    delegate bool ShapeUnwrapMatcher(string token, out string label, out Shape shape);

    static readonly ShapeUnwrapMatcher[] Matchers =
    [
        TryDoubleCircle,
        TryCircle,
        TrySubroutine,
        TryHexagon,
        TryStadium,
        TryDatabase,
        TryParallelogram,
        TryTrapezoid,
        TryTrapezoidAlt,
        TryParallelogramAlt,
        TryAsymmetric,
        TryRounded,
        TryDiamond,
        TryRectangle,
    ];

    internal static bool TryUnwrap(string token, out string label, out Shape shape)
    {
        label = token;
        shape = Shape.Rectangle;
        if (token.Length < 2)
            return false;

        foreach (var matcher in Matchers)
        {
            if (matcher(token, out label, out shape))
                return true;
        }

        return false;
    }

    static bool TrySubroutine(string token, out string label, out Shape shape) =>
        TryDelimited(token, "[[", "]]", Shape.Subroutine, out label, out shape);

    static bool TryHexagon(string token, out string label, out Shape shape) =>
        TryDelimited(token, "{{", "}}", Shape.Hexagon, out label, out shape);

    static bool TryStadium(string token, out string label, out Shape shape) =>
        TryDelimited(token, "([", "])", Shape.Stadium, out label, out shape);

    static bool TryDatabase(string token, out string label, out Shape shape) =>
        TryDelimited(token, "[(", ")]", Shape.Database, out label, out shape);

    static bool TryParallelogram(string token, out string label, out Shape shape) =>
        TryDelimited(token, "[/", "/]", Shape.Parallelogram, out label, out shape);

    static bool TryTrapezoid(string token, out string label, out Shape shape) =>
        TryDelimited(token, "[/", "\\]", Shape.Trapezoid, out label, out shape);

    static bool TryTrapezoidAlt(string token, out string label, out Shape shape) =>
        TryDelimited(token, "[\\", "/]", Shape.TrapezoidAlt, out label, out shape);

    static bool TryParallelogramAlt(string token, out string label, out Shape shape) =>
        TryDelimited(token, "[\\", "\\]", Shape.ParallelogramAlt, out label, out shape);

    static bool TryRounded(string token, out string label, out Shape shape) =>
        TryCharWrapped(token, '(', ')', Shape.Rounded, out label, out shape);

    static bool TryDiamond(string token, out string label, out Shape shape) =>
        TryCharWrapped(token, '{', '}', Shape.Diamond, out label, out shape);

    static bool TryRectangle(string token, out string label, out Shape shape) =>
        TryCharWrapped(token, '[', ']', Shape.Rectangle, out label, out shape);

    static bool TryDoubleCircle(string token, out string label, out Shape shape)
    {
        label = token;
        shape = Shape.Rectangle;
        if (!token.StartsWith("(((", StringComparison.Ordinal) || !token.EndsWith(")))", StringComparison.Ordinal))
            return false;
        label = token[3..^3];
        shape = Shape.DoubleCircle;
        return true;
    }

    static bool TryCircle(string token, out string label, out Shape shape)
    {
        label = token;
        shape = Shape.Rectangle;
        if (!token.StartsWith("((", StringComparison.Ordinal) || !token.EndsWith("))", StringComparison.Ordinal))
            return false;
        label = token[2..^2];
        shape = Shape.Circle;
        return true;
    }

    static bool TryDelimited(
        string token,
        string start,
        string end,
        Shape matched,
        out string label,
        out Shape shape)
    {
        label = token;
        shape = Shape.Rectangle;
        if (!token.StartsWith(start, StringComparison.Ordinal) || !token.EndsWith(end, StringComparison.Ordinal))
            return false;
        label = token[start.Length..^end.Length];
        shape = matched;
        return true;
    }

    static bool TryAsymmetric(string token, out string label, out Shape shape)
    {
        label = token;
        shape = Shape.Rectangle;
        if (!token.StartsWith(">", StringComparison.Ordinal) || !token.EndsWith("]", StringComparison.Ordinal))
            return false;
        label = token[1..^1];
        shape = Shape.Asymmetric;
        return true;
    }

    static bool TryCharWrapped(
        string token,
        char start,
        char end,
        Shape matched,
        out string label,
        out Shape shape)
    {
        label = token;
        shape = Shape.Rectangle;
        if (!token.StartsWith(start) || !token.EndsWith(end))
            return false;
        label = token[1..^1];
        shape = matched;
        return true;
    }
}