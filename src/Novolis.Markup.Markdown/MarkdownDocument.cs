using System.Collections;
using System.Text;
using System.Text.RegularExpressions;

// ReSharper disable CheckNamespace
namespace Novolis.Markup.Markdown;

/// <summary>Represents MarkdownDocument.</summary>
public class MarkdownDocument() : IMarkdownDocument
{
    private readonly SortedList<int, IMarkdownSection> _sections = new();
    private readonly Dictionary<IMarkdownSection, MarkdownLocation> _locations =
        new(ReferenceEqualityComparer.Instance);
    private readonly List<MarkdownSyntaxIssue> _issues = [];

    /// <summary>Front matter. Empty until <see cref="WithFrontMatter(MarkdownFrontMatter?)"/> or <see cref="Parse(string)"/> reads one.</summary>
    public MarkdownFrontMatter FrontMatter { get; private set; } = MarkdownFrontMatter.Empty;

    /// <inheritdoc />
    public IReadOnlyList<MarkdownSyntaxIssue> Issues => _issues;

    /// <summary>Gets Enumerator</summary>
    public IMarkdownSection this[int index] => _sections[index];

    /// <summary>ToString operation.</summary>
    public IEnumerator<IMarkdownSection> GetEnumerator() => _sections.Values.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>ToString operation.</summary>
    public override string ToString()
    {
        var body = string.Join(IMarkdownSection.NewLine, _sections.Values.Select(static x => x.ToString()));
        if (FrontMatter.IsEmpty)
            return body + IMarkdownSection.NewLine;

        if (_sections.Count == 0)
            return FrontMatter.ToMarkdown();

        return FrontMatter.ToMarkdown() + "\n" + body + IMarkdownSection.NewLine;
    }

    /// <summary>Replaces the front matter.</summary>
    public IMarkdownDocument WithFrontMatter(MarkdownFrontMatter? frontMatter)
    {
        FrontMatter = frontMatter ?? MarkdownFrontMatter.Empty;
        return this;
    }

    /// <summary>Sets one front matter field, keeping the other fields.</summary>
    public IMarkdownDocument WithFrontMatter(string key, string? value)
    {
        FrontMatter = FrontMatter.With(key, value);
        return this;
    }

    /// <summary>With operation.</summary>
    public IMarkdownDocument With(IMarkdownSection section)
    {
        _sections.Add(_sections.Count, section);
        return this;
    }

    /// <summary>With operation.</summary>
    public IMarkdownDocument With(IEnumerable<IMarkdownSection> sections)
    {
        if (sections is IMarkdownDocument source)
            ImportProvenance(source);
        foreach (var section in sections)
        {
            _sections.Add(_sections.Count, section);
        }
        return this;
    }

    /// <inheritdoc />
    public bool TryGetLocation(IMarkdownSection section, out MarkdownLocation location) =>
        _locations.TryGetValue(section, out location!);

    /// <summary>Copies location and issue metadata from <paramref name="source"/> for shared section instances.</summary>
    public void ImportProvenance(IMarkdownDocument source)
    {
        ArgumentNullException.ThrowIfNull(source);
        foreach (var section in source)
        {
            if (source.TryGetLocation(section, out var location))
                _locations[section] = location;
        }

        if (source.Issues.Count > 0)
            _issues.AddRange(source.Issues);
    }

    static readonly Regex OrderedItem = new(@"^(?<indent>\s*)\d+\.\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    static readonly Regex UnorderedItem = new(@"^(?<indent>\s*)([-*])\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    static readonly Regex ThematicBreak = new(@"^\s{0,3}([-*_])\1{2,}\s*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    // Opening fence: optional language plus optional info string (CommonMark).
    static readonly Regex FenceOpen = new(
        @"^\s{0,3}```(?:\s*([\w+-]+))?(?:\s+.*)?\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Closing fence: backticks only (no info string), matching CommonMark.
    static readonly Regex FenceClose = new(
        @"^\s{0,3}```\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Parses a Markdown string into a document (front matter, headings, paragraphs with inlines, lists, tables, fences, HR, quotes/callouts).</summary>
    public static IMarkdownDocument Parse(string markdown) =>
        Parse(markdown, context: null);

    /// <summary>
    /// Parses Markdown with optional source provenance. Unclosed fences become
    /// <see cref="MarkdownSyntaxIssue"/> entries and do not emit a swallowed code block.
    /// </summary>
    public static IMarkdownDocument Parse(string markdown, MarkdownParseContext? context)
    {
        var document = new MarkdownDocument();
        var text = (markdown ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n");
        if (text.Length > 0 && text[0] == '\uFEFF')
            text = text[1..];
        var lines = text.Split('\n');
        var i = 0;
        var path = context?.Path;
        var lineOffset = context?.LineOffset ?? 0;
        string? nearestHeading = null;
        var blockIndex = 0;

        int FileLine(int zeroBasedIndex) => zeroBasedIndex + 1 + lineOffset;

        void AddSection(IMarkdownSection section, int startZeroBased, int endZeroBasedInclusive, string blockKind)
        {
            document._sections.Add(document._sections.Count, section);
            document._locations[section] = new MarkdownLocation(
                path,
                FileLine(startZeroBased),
                FileLine(endZeroBasedInclusive),
                nearestHeading,
                blockKind,
                blockIndex++);
        }

        if (MarkdownFrontMatter.TryParse(lines, i, out var frontMatter, out var afterFrontMatter))
        {
            document.WithFrontMatter(frontMatter);
            i = afterFrontMatter;
        }

        while (i < lines.Length)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                i++;
                continue;
            }

            var fence = FenceOpen.Match(lines[i]);
            if (fence.Success)
            {
                var openerZero = i;
                var lang = fence.Groups[1].Value.Trim();
                i++;
                var code = new StringBuilder();
                while (i < lines.Length && !FenceClose.IsMatch(lines[i]))
                {
                    // Nested ```lang openers are content, not closers (CommonMark).
                    if (code.Length > 0)
                        code.Append('\n');
                    code.Append(lines[i]);
                    i++;
                }

                if (i >= lines.Length)
                {
                    // Recover: emit the fence contents and keep parsing nothing further.
                    AddSection(
                        new MarkdownCodeBlock(code.ToString(), lang),
                        openerZero,
                        System.Math.Max(openerZero, lines.Length - 1),
                        "code-fence");
                    document._issues.Add(new MarkdownSyntaxIssue(
                        "unclosed-fence",
                        $"Unclosed code fence starting at line {FileLine(openerZero)}; closed at end of file.",
                        path,
                        FileLine(openerZero),
                        FileLine(System.Math.Max(openerZero, lines.Length - 1)),
                        nearestHeading,
                        "code-fence",
                        Severity: "warning"));
                    break;
                }

                var closerZero = i;
                i++; // closing fence
                AddSection(new MarkdownCodeBlock(code.ToString(), lang), openerZero, closerZero, "code-fence");
                continue;
            }

            if (ThematicBreak.IsMatch(lines[i]) && !lines[i].TrimStart().StartsWith("#", StringComparison.Ordinal))
            {
                // Avoid treating "***" scene breaks that are only asterisks as HR when mid-paragraph;
                // standalone thematic lines become horizontal rules (mapper → SceneBreak).
                var hrStart = i;
                AddSection(new MarkdownHorizontalRule(), hrStart, hrStart, "horizontal-rule");
                i++;
                continue;
            }

            if (lines[i].StartsWith('#'))
            {
                var headerStart = i;
                var header = lines[i];
                var level = header.TakeWhile(static x => x == '#').Count();
                var headerText = header[level..].Trim();
                nearestHeading = headerText;
                AddSection(new MarkdownHeader(headerText, level), headerStart, headerStart, "heading");
                i++;
                ConsumeQuoteBlock(lines, ref i, AddSection);
                continue;
            }

            if (lines[i].StartsWith('>'))
            {
                ConsumeQuoteBlock(lines, ref i, AddSection);
                continue;
            }

            if (UnorderedItem.IsMatch(lines[i]) && !ThematicBreak.IsMatch(lines[i]))
            {
                var listStart = i;
                var items = new List<string>();
                while (i < lines.Length && UnorderedItem.IsMatch(lines[i]) && !ThematicBreak.IsMatch(lines[i]))
                {
                    var m = UnorderedItem.Match(lines[i]);
                    var depth = NestDepth(m.Groups["indent"].Value);
                    var body = lines[i][m.Length..].Trim();
                    items.Add(EncodeNestDepth(depth) + body);
                    i++;
                }

                AddSection(new MarkdownUnorderedList(items), listStart, i - 1, "unordered-list");
                continue;
            }

            if (OrderedItem.IsMatch(lines[i]))
            {
                var listStart = i;
                var items = new List<string>();
                while (i < lines.Length && OrderedItem.IsMatch(lines[i]))
                {
                    var m = OrderedItem.Match(lines[i]);
                    var depth = NestDepth(m.Groups["indent"].Value);
                    var body = lines[i][m.Length..].Trim();
                    items.Add(EncodeNestDepth(depth) + body);
                    i++;
                }

                AddSection(new MarkdownOrderedList(items), listStart, i - 1, "ordered-list");
                continue;
            }

            if (lines[i].StartsWith('|'))
            {
                var tableStart = i;
                var tableLines = new List<string>();
                while (i < lines.Length && lines[i].StartsWith('|'))
                {
                    tableLines.Add(lines[i].Trim().Trim('|').Trim());
                    i++;
                }

                if (tableLines.Count > 0)
                {
                    var headers = SplitTableCells(tableLines[0]);
                    var rows = tableLines.Skip(1)
                        .Where(static l => !l.All(static c => c is '-' or '|' or ':' or ' ' or '\\'))
                        .Select(static x => (IEnumerable<string>)SplitTableCells(x))
                        .ToArray();
                    AddSection(new MarkdownTable<string>(headers, rows), tableStart, i - 1, "table");
                }

                continue;
            }

            // Paragraph: consume until blank line or block start.
            var paraStart = i;
            var paraLines = new List<string>();
            while (i < lines.Length
                   && !string.IsNullOrWhiteSpace(lines[i])
                   && !lines[i].StartsWith('#')
                   && !lines[i].StartsWith('>')
                   && !lines[i].StartsWith("|")
                   && !(UnorderedItem.IsMatch(lines[i]) && !ThematicBreak.IsMatch(lines[i]))
                   && !OrderedItem.IsMatch(lines[i])
                   && !FenceOpen.IsMatch(lines[i])
                   && !ThematicBreak.IsMatch(lines[i]))
            {
                paraLines.Add(lines[i]);
                i++;
            }

            if (paraLines.Count > 0)
                AddSection(ParseInlineParagraph(string.Join('\n', paraLines)), paraStart, i - 1, "paragraph");
        }

        return document;
    }

    delegate void AddSectionFn(IMarkdownSection section, int startZeroBased, int endZeroBasedInclusive, string blockKind);

    static void ConsumeQuoteBlock(string[] lines, ref int i, AddSectionFn addSection)
    {
        var quoteStart = i;
        var quoteLines = new List<string>();
        while (i < lines.Length && lines[i].StartsWith('>'))
        {
            quoteLines.Add(lines[i][1..].Trim());
            i++;
        }

        if (quoteLines.Count == 0)
            return;

        var kind = quoteLines.Any(static line => line.StartsWith("[!", StringComparison.Ordinal))
            ? "callout"
            : "quote";
        addSection(new MarkdownQuote(string.Join('\n', quoteLines)), quoteStart, i - 1, kind);
    }

    /// <summary>
    /// Splits a table row on unescaped pipes and turns <c>\|</c> into a literal pipe
    /// so code spans like <c>`pipe\|safe`</c> stay in one cell.
    /// </summary>
    internal static string[] SplitTableCells(string line)
    {
        var cells = new List<string>();
        var buffer = new StringBuilder();
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '\\' && i + 1 < line.Length && line[i + 1] == '|')
            {
                buffer.Append('|');
                i++;
                continue;
            }

            if (line[i] == '|')
            {
                cells.Add(buffer.ToString().Trim());
                buffer.Clear();
                continue;
            }

            buffer.Append(line[i]);
        }

        cells.Add(buffer.ToString().Trim());
        return cells.ToArray();
    }

    /// <summary>Nest depth from leading spaces (2 spaces or 1 tab ≈ one level).</summary>
    internal static int NestDepth(string indent)
    {
        if (string.IsNullOrEmpty(indent))
            return 0;
        var cols = 0;
        foreach (var ch in indent)
            cols += ch == '\t' ? 2 : 1;
        return System.Math.Clamp(cols / 2, 0, 8);
    }

    /// <summary>Stores nest depth as leading U+0001 markers (stripped by list ToString / PDF mapper).</summary>
    internal static string EncodeNestDepth(int depth) =>
        depth <= 0 ? string.Empty : new string('\u0001', depth);

    /// <summary>Reads nest depth encoded by <see cref="EncodeNestDepth"/>.</summary>
    public static int DecodeNestDepth(string item, out string body)
    {
        var depth = 0;
        while (depth < item.Length && item[depth] == '\u0001')
            depth++;
        body = item[depth..];
        return depth;
    }

    /// <summary>Parses common inline markers into paragraph items.</summary>
    internal static IMarkdownParagraph ParseInlineParagraph(string text)
    {
        var paragraph = new MarkdownParagraph();
        var i = 0;
        var buffer = new StringBuilder();

        void FlushText()
        {
            if (buffer.Length == 0)
                return;
            paragraph.WithText(buffer.ToString());
            buffer.Clear();
        }

        while (i < text.Length)
        {
            if (text[i] == '`' && TryReadDelimited(text, i, "`", out var code, out var afterCode))
            {
                FlushText();
                paragraph.WithCode(code);
                i = afterCode;
                continue;
            }

            if (text.AsSpan(i).StartsWith("**") && TryReadDelimited(text, i, "**", out var bold, out var afterBold))
            {
                FlushText();
                paragraph.WithBold(bold);
                i = afterBold;
                continue;
            }

            if (text[i] == '*' && TryReadDelimited(text, i, "*", out var italic, out var afterItalic)
                && !text.AsSpan(i).StartsWith("**"))
            {
                FlushText();
                paragraph.WithItalic(italic);
                i = afterItalic;
                continue;
            }

            if (text[i] == '!'
                && i + 1 < text.Length
                && text[i + 1] == '['
                && TryReadLink(text, i + 1, out var imageAlt, out var imageUrl, out var afterImage))
            {
                FlushText();
                paragraph.WithImage(imageAlt, imageUrl);
                i = afterImage;
                continue;
            }

            if (text[i] == '[' && TryReadLink(text, i, out var label, out var url, out var afterLink))
            {
                FlushText();
                paragraph.WithLink(label, url);
                i = afterLink;
                continue;
            }

            buffer.Append(text[i]);
            i++;
        }

        FlushText();
        return paragraph;
    }

    static bool TryReadDelimited(string text, int start, string delim, out string inner, out int end)
    {
        inner = string.Empty;
        end = start;
        if (!text.AsSpan(start).StartsWith(delim))
            return false;
        var open = start + delim.Length;
        var close = text.IndexOf(delim, open, StringComparison.Ordinal);
        if (close < 0)
            return false;
        inner = text[open..close];
        end = close + delim.Length;
        return true;
    }

    static bool TryReadLink(string text, int start, out string label, out string url, out int end)
    {
        label = string.Empty;
        url = string.Empty;
        end = start;
        if (text[start] != '[')
            return false;
        var closeLabel = text.IndexOf(']', start + 1);
        if (closeLabel < 0 || closeLabel + 1 >= text.Length || text[closeLabel + 1] != '(')
            return false;
        var closeUrl = text.IndexOf(')', closeLabel + 2);
        if (closeUrl < 0)
            return false;
        label = text[(start + 1)..closeLabel];
        url = text[(closeLabel + 2)..closeUrl];
        end = closeUrl + 1;
        return true;
    }

    /// <summary>Creates a resource.</summary>
    public static IMarkdownDocument Empty => new MarkdownDocument();

    /// <summary>Creates a resource.</summary>
    public static IMarkdownDocument Create(params IMarkdownSection[] sections) => new MarkdownDocument().With(sections);

    /// <summary>Creates a resource.</summary>
    public static IMarkdownDocument Create(IEnumerable<IMarkdownSection> sections) => new MarkdownDocument().With(sections);

    /// <summary>Creates a resource.</summary>
    public static IMarkdownDocument Create(params string[] sections) => new MarkdownDocument().With(sections.Select(x => new MarkdownParagraph().WithText(x)));

    /// <summary>Creates a resource.</summary>
    public static IMarkdownDocument Create(IEnumerable<string> sections) => new MarkdownDocument().With(sections.Select(x => new MarkdownParagraph().WithText(x)));
}
