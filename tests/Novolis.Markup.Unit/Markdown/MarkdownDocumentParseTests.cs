namespace Novolis.Markup.Markdown.Tests;

public sealed class MarkdownDocumentParseTests
{
    [Test]
    public async Task Parse_HeaderParagraphAndList()
    {
        var md = "# Title\n\nHello world.\n\n- one\n- two";
        var doc = MarkdownDocument.Parse(md);
        var text = doc.ToString();

        await Assert.That(text).Contains("# Title");
        await Assert.That(text).Contains("Hello world.");
        await Assert.That(text).Contains("- one");
        await Assert.That(text).Contains("- two");
    }

    [Test]
    public async Task Parse_QuoteAndOrderedList()
    {
        var md = "> quoted line\n\n1. first\n2. second";
        var doc = MarkdownDocument.Parse(md);
        var text = doc.ToString();

        await Assert.That(text).Contains("> quoted line");
        await Assert.That(text).Contains("1. first");
        await Assert.That(text).Contains("2. second");
    }

    [Test]
    public async Task Parse_keeps_callouts_immediately_under_h1()
    {
        var md = """
            # Chapter 144 - Dress Uniform
            > [!date] 2497.110
            > [!time] 17:40
            > [!system] System Y982283
            > [!location] Earth Fleet battlecruiser, Quartermaster's office

            The door to the quartermaster's office slid open.
            """;
        var doc = MarkdownDocument.Parse(md);
        var text = doc.ToString();

        await Assert.That(text).Contains("# Chapter 144 - Dress Uniform");
        await Assert.That(text).Contains("> [!date] 2497.110");
        await Assert.That(text).Contains("> [!location] Earth Fleet battlecruiser, Quartermaster's office");
        await Assert.That(text).Contains("quartermaster's office slid open");
    }

    [Test]
    public async Task Parse_MergesConsecutiveQuoteLines()
    {
        var doc = MarkdownDocument.Parse("> **Target Service:** `DocFlow`\n> **Topic:** Pipeline");
        var quotes = doc.OfType<IMarkdownQuote>().ToArray();
        await Assert.That(quotes.Length).IsEqualTo(1);
        var lines = quotes[0].Text.ToArray();
        await Assert.That(lines.Length).IsEqualTo(2);
        await Assert.That(lines[0]).Contains("Target Service");
        await Assert.That(lines[1]).Contains("Topic");
    }

    [Test]
    public async Task Parse_Table()
    {
        var md = "| A | B |\n| 1 | 2 |";
        var doc = MarkdownDocument.Parse(md);
        var text = doc.ToString();

        await Assert.That(text).Contains("| A | B |");
        await Assert.That(text).Contains("| 1 | 2 |");
    }

    [Test]
    public async Task Parse_Table_KeepsEscapedPipeInsideCell()
    {
        var md = """
            | Feature | Markup | Expected |
            | --- | --- | --- |
            | Code | `pipe\|safe` | monospace, no broken columns |
            """;
        var doc = MarkdownDocument.Parse(md);
        var table = doc.OfType<IMarkdownTable>().Single();
        await Assert.That(table.Headers.Count()).IsEqualTo(3);
        var row = table.Rows.Single().ToArray();
        await Assert.That(row.Length).IsEqualTo(3);
        await Assert.That(row[1]).IsEqualTo("`pipe|safe`");
        await Assert.That(row[2]).IsEqualTo("monospace, no broken columns");
    }

    [Test]
    public async Task Parse_NestedUnorderedList_PreservesIndent()
    {
        var md = "- parent\n  - child\n    - grandchild";
        var doc = MarkdownDocument.Parse(md);
        var text = doc.ToString();

        await Assert.That(text).Contains("- parent");
        await Assert.That(text).Contains("  - child");
        await Assert.That(text).Contains("    - grandchild");
    }

    [Test]
    public async Task Parse_FencedCodeAndThematicBreak()
    {
        var md = "```csharp\nvar x = 1;\n```\n\n---\n\nAfter.";
        var doc = MarkdownDocument.Parse(md);
        var text = doc.ToString();

        await Assert.That(text).Contains("```csharp");
        await Assert.That(text).Contains("var x = 1;");
        await Assert.That(text).Contains("---");
        await Assert.That(text).Contains("After.");
    }

    [Test]
    public async Task Create_FromSectionsAndStrings()
    {
        var doc = MarkdownDocument.Create("alpha", "beta");
        await Assert.That(doc.ToString()).Contains("alpha");
        await Assert.That(doc.ToString()).Contains("beta");
    }

    [Test]
    public async Task Parse_FrontMatter_IsFieldsNotBody()
    {
        var md = """
            ---
            Title: Harbor Notes
            Tags: freight, fog
            Author: Novolis
            ---

            # Heading

            The ship sailed.
            """;
        var doc = MarkdownDocument.Parse(md);

        await Assert.That(doc.FrontMatter.Title).IsEqualTo("Harbor Notes");
        await Assert.That(doc.FrontMatter.Get("Author")).IsEqualTo("Novolis");
        await Assert.That(doc.FrontMatter.Tags.Count).IsEqualTo(2);
        await Assert.That(doc.FrontMatter.Tags[0]).IsEqualTo("freight");
        await Assert.That(doc.FrontMatter.Tags[1]).IsEqualTo("fog");
        await Assert.That(doc.OfType<IMarkdownHorizontalRule>().Count()).IsEqualTo(0);
        await Assert.That(doc.OfType<IMarkdownHeader>().Count()).IsEqualTo(1);

        var html = doc.ToHtml();
        await Assert.That(html).Contains("Heading");
        await Assert.That(html.Contains("Harbor Notes", StringComparison.Ordinal)).IsFalse();
        await Assert.That(html.Contains("freight", StringComparison.Ordinal)).IsFalse();

        var again = MarkdownDocument.Parse(doc.ToString());
        await Assert.That(again.FrontMatter.Title).IsEqualTo("Harbor Notes");
        await Assert.That(again.FrontMatter.Tags[1]).IsEqualTo("fog");
        await Assert.That(again.ToString()).Contains("# Heading");
    }

    [Test]
    public async Task Parse_FrontMatter_ListAndQuotedTitle()
    {
        var md = """
            ---
            Title: "Hello: World"
            Tags:
              - alpha
              - beta
            ---

            Body
            """;
        var doc = MarkdownDocument.Parse(md);
        await Assert.That(doc.FrontMatter.Title).IsEqualTo("Hello: World");
        await Assert.That(doc.FrontMatter.Tags.Count).IsEqualTo(2);
        await Assert.That(doc.FrontMatter.Tags[0]).IsEqualTo("alpha");
        await Assert.That(doc.FrontMatter.Tags[1]).IsEqualTo("beta");
        await Assert.That(doc.ToString()).Contains("Body");
    }

    [Test]
    public async Task Parse_LeadingThematicBreak_IsNotFrontMatter()
    {
        var doc = MarkdownDocument.Parse("---\n\nAfter.");
        await Assert.That(doc.FrontMatter.IsEmpty).IsTrue();
        await Assert.That(doc.OfType<IMarkdownHorizontalRule>().Count()).IsEqualTo(1);
        await Assert.That(doc.ToString()).Contains("After.");
    }

    [Test]
    public async Task Parse_InvalidFrontMatter_StaysThematicBreak()
    {
        var doc = MarkdownDocument.Parse("---\nnot a field\n---\n\n# Heading");
        await Assert.That(doc.FrontMatter.IsEmpty).IsTrue();
        await Assert.That(doc.OfType<IMarkdownHorizontalRule>().Count()).IsEqualTo(2);
        await Assert.That(doc.ToString()).Contains("# Heading");
    }

    [Test]
    public async Task WithFrontMatter_RoundTripsFields()
    {
        var doc = new MarkdownDocument()
            .WithFrontMatter("Title", "Harbor")
            .WithFrontMatter("Tags", "freight, fog")
            .WithHeader("Harbor");

        var again = MarkdownDocument.Parse(doc.ToString());
        await Assert.That(again.FrontMatter.Title).IsEqualTo("Harbor");
        await Assert.That(again.FrontMatter.Tags[0]).IsEqualTo("freight");
        await Assert.That(again.FrontMatter.Fields.Count).IsEqualTo(2);
    }

    [Test]
    public async Task With_MultipleSections_ReturnsSameDocument()
    {
        var doc = new MarkdownDocument();
        var result = doc.With([new MarkdownHeader("H"), new MarkdownParagraph().WithText("body")]);
        await Assert.That(result).IsEqualTo(doc);
        await Assert.That(doc.ToString()).Contains("# H");
        await Assert.That(doc.ToString()).Contains("body");
    }

    [Test]
    public async Task Parse_UnclosedFence_EmitsCodeAndWarning()
    {
        var md = """
            # Intro

            ```csharp
            var broken = true;

            More prose after the opener.
            """;
        var doc = MarkdownDocument.Parse(md, new MarkdownParseContext("chapter.md"));

        var code = doc.OfType<IMarkdownCodeBlock>().Single();
        await Assert.That(code.Code).Contains("var broken = true;");
        await Assert.That(code.Code).Contains("More prose after the opener.");
        await Assert.That(doc.Issues.Count).IsEqualTo(1);
        var issue = doc.Issues[0];
        await Assert.That(issue.Code).IsEqualTo("unclosed-fence");
        await Assert.That(issue.Severity).IsEqualTo("warning");
        await Assert.That(issue.IsFatal).IsFalse();
        await Assert.That(issue.Path).IsEqualTo("chapter.md");
        await Assert.That(issue.StartLine).IsEqualTo(3);
        await Assert.That(issue.NearestHeading).IsEqualTo("Intro");
        await Assert.That(issue.BlockKind).IsEqualTo("code-fence");
        await Assert.That(doc.ToString()).Contains("# Intro");
    }

    [Test]
    public async Task Parse_FenceWithInfoString_DoesNotTreatLangOpenerAsCloser()
    {
        var md = """
            ```yaml - name: Test with coverage
              run: dotnet test
            ```

            ```xml
            <PropertyGroup />
            ```
            """;
        var doc = MarkdownDocument.Parse(md);
        var fences = doc.OfType<IMarkdownCodeBlock>().ToArray();
        await Assert.That(fences.Length).IsEqualTo(2);
        await Assert.That(fences[0].Language).IsEqualTo("yaml");
        await Assert.That(fences[0].Code).Contains("run: dotnet test");
        await Assert.That(fences[1].Language).IsEqualTo("xml");
        await Assert.That(fences[1].Code).Contains("<PropertyGroup />");
        await Assert.That(doc.Issues).IsEmpty();
    }

    [Test]
    public async Task Parse_WithContext_RecordsLocationOnFence()
    {
        var md = "```\ncode\n```\n";
        var doc = MarkdownDocument.Parse(md, new MarkdownParseContext(@"C:\books\ch.md", LineOffset: 2));
        var fence = doc.OfType<IMarkdownCodeBlock>().Single();
        await Assert.That(doc.TryGetLocation(fence, out var location)).IsTrue();
        await Assert.That(location.Path).IsEqualTo(@"C:\books\ch.md");
        await Assert.That(location.StartLine).IsEqualTo(3);
        await Assert.That(location.EndLine).IsEqualTo(5);
        await Assert.That(location.BlockKind).IsEqualTo("code-fence");
        await Assert.That(location.BlockIndex).IsEqualTo(0);
    }
}
