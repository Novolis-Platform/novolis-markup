// ReSharper disable CheckNamespace
namespace Novolis.Markup.Markdown;

/// <summary>Parse-time issue that blocks reliable layout of a Markdown file.</summary>
/// <param name="Code">Stable diagnostic code (for example <c>unclosed-fence</c>).</param>
/// <param name="Message">Human-readable description.</param>
/// <param name="Path">Optional source file path.</param>
/// <param name="StartLine">1-based line of the issue when known.</param>
/// <param name="EndLine">1-based end line when known.</param>
/// <param name="NearestHeading">Nearest preceding heading text when known.</param>
/// <param name="BlockKind">Block kind associated with the issue.</param>
public sealed record MarkdownSyntaxIssue(
    string Code,
    string Message,
    string? Path = null,
    int? StartLine = null,
    int? EndLine = null,
    string? NearestHeading = null,
    string? BlockKind = null);
