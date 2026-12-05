namespace Novolis.Markup.Mermaid;

/// <summary>Shape delimiter helpers.</summary>
public static class ShapeExtensions
{
    /// <summary>Wraps a label in the Mermaid shape delimiters for this shape.</summary>
    public static string Wrap(this Shape shape, string label) => shape switch
    {
        Shape.Circle => $"(({label}))",
        Shape.DoubleCircle => $"((({label})))",
        Shape.Subroutine => $"[[{label}]]",
        Shape.Rounded => $"({label})",
        Shape.Stadium => $"([{label}])",
        Shape.Hexagon => $"{{{{{label}}}}}",
        Shape.Database => $"[({label})]",
        Shape.Diamond or Shape.Rhombus => $"{{{label}}}",
        Shape.Parallelogram => $"[/{label}/]",
        Shape.ParallelogramAlt => $"[\\{label}\\]",
        Shape.Asymmetric => $">{label}]",
        Shape.Trapezoid => $"[/{label}\\]",
        Shape.TrapezoidAlt => $"[\\{label}/]",
        _ => $"[{label}]",
    };

    /// <summary>Parses a shape wrapper such as <c>[A]</c> or <c>((A))</c>.</summary>
    public static bool TryUnwrap(string token, out string label, out Shape shape) =>
        ShapeUnwrapParser.TryUnwrap(token, out label, out shape);
}
