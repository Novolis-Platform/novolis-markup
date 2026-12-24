using System.Runtime.CompilerServices;

namespace Novolis.Markup.Markdown;

internal sealed class MarkdownSiteNotes
{
    private static readonly ConditionalWeakTable<IMarkdownDocument, MarkdownSiteNotes> Table = new();

    public List<string> Related { get; } = [];

    public List<string> Media { get; } = [];

    public static MarkdownSiteNotes For(IMarkdownDocument document) =>
        Table.GetValue(document, static _ => new MarkdownSiteNotes());

    public static MarkdownSiteNotes? TryGet(IMarkdownDocument document) =>
        Table.TryGetValue(document, out var notes) ? notes : null;
}
