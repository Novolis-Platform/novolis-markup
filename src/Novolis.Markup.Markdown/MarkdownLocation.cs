// ReSharper disable CheckNamespace
namespace Novolis.Markup.Markdown;

/// <summary>Source provenance for a parsed Markdown section.</summary>
/// <param name="Path">Optional absolute or workspace-relative file path.</param>
/// <param name="StartLine">1-based inclusive start line in the source file.</param>
/// <param name="EndLine">1-based inclusive end line in the source file.</param>
/// <param name="NearestHeading">Nearest preceding heading text when known.</param>
/// <param name="BlockKind">Stable block kind token (code-fence, callout, paragraph, …).</param>
/// <param name="BlockIndex">0-based index among emitted body sections in the document.</param>
public sealed record MarkdownLocation(
    string? Path,
    int StartLine,
    int EndLine,
    string? NearestHeading,
    string BlockKind,
    int BlockIndex);
