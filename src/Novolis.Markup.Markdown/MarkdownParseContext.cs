// ReSharper disable CheckNamespace
namespace Novolis.Markup.Markdown;

/// <summary>Optional provenance supplied when parsing Markdown from a file.</summary>
/// <param name="Path">Absolute or workspace-relative source path.</param>
/// <param name="LineOffset">
/// Number of lines removed before the parsed text (for example YAML front matter stripped by the caller).
/// Added to every reported 1-based line so diagnostics point at the original file.
/// </param>
public sealed record MarkdownParseContext(string? Path = null, int LineOffset = 0);
