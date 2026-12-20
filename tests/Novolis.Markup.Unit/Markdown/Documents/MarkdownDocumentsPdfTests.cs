using System.Text;
using Novolis.Documents;
using Novolis.Markup.Markdown;
using Novolis.Markup.Markdown.Documents;
using TUnit.Core;
using DocumentSection = Novolis.Documents.Section;

namespace Novolis.Markup.Unit.Markdown.Documents;

public sealed class MarkdownDocumentsPdfTests
{
    static IMarkdownDocument SampleDocument() => new MarkdownDocument()
        .WithHeader("Duckville Harbor")
        .With(new MarkdownParagraph().WithText("Freight bells marked the hour across the strait."))
        .WithHeader("Quay-side", 2)
        .With(new MarkdownParagraph().WithText("Spray bit the quay stones while fog settled low."))
        .With(new MarkdownHorizontalRule())
        .WithHeader("Lien notes", 3)
        .WithUnorderedList("Bonded cargo waited in the shed", "The chart was folded twice")
        .WithOrderedList("Check the manifest", "Cast off at first light");

    [Test]
    public async Task Mapper_reads_front_matter_title_author_and_tags()
    {
        var md = """
            ---
            Title: Harbor Notes
            Author: Novolis
            Tags: freight, fog
            Date: 2026-10-25
            ---

            # Chapter

            Body.
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md);
        await Assert.That(doc.Meta.Title).IsEqualTo("Harbor Notes");
        await Assert.That(doc.Meta.Author).IsEqualTo("Novolis");
        await Assert.That(doc.Meta.Keywords.Count).IsEqualTo(2);
        await Assert.That(doc.Meta.Keywords[0]).IsEqualTo("freight");
        await Assert.That(doc.Meta.Keywords[1]).IsEqualTo("fog");
        await Assert.That(doc.Meta.Date).IsEqualTo(new DateOnly(2026, 10, 25));
    }

    [Test]
    public async Task Mapper_maps_headings_scene_break_and_lists()
    {
        var doc = MarkdownPagedDocumentMapper.FromDocument(SampleDocument(), new MarkdownPagedExportOptions
        {
            Title = "Duckville Harbor",
            Author = "Novolis",
            IncludeCover = true,
            IncludeToc = true,
        });

        await Assert.That(doc.Meta.Title).IsEqualTo("Duckville Harbor");
        await Assert.That(doc.Body.OfType<HeadingBlock>().Count()).IsEqualTo(3);
        await Assert.That(doc.Body.OfType<SceneBreakBlock>().Count()).IsEqualTo(1);
        await Assert.That(doc.Body.OfType<ParagraphBlock>().Any(p => p.Text.StartsWith('•'))).IsTrue();
        await Assert.That(doc.Body.OfType<ParagraphBlock>().Any(p => p.Text.StartsWith("1."))).IsTrue();
        await Assert.That(doc.Sections.OfType<DocumentSection>().Any(section =>
                section.Contents.OfType<Heading>().Any(heading => heading.Value == "Duckville Harbor")))
            .IsTrue();
        await Assert.That(doc.Sections.OfType<TableSection>()).IsEmpty();
    }

    [Test]
    public async Task Mapper_groups_chapter_callouts_into_dateline_table()
    {
        var md = """
            # Chapter 144 - Dress Uniform
            > [!date] 2497.110
            > [!time] 17:40
            > [!system] System Y982283
            > [!location] Earth Fleet battlecruiser, Quartermaster's office

            The door to the quartermaster's office slid open.
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            Title = "Calypso",
            IncludeCover = false,
            IncludeToc = false,
        });

        await Assert.That(doc.Header).IsNotNull();
        await Assert.That(doc.Header!.UseChapterTitle).IsTrue();

        var box = doc.Body.OfType<TextBoxBlock>().FirstOrDefault();
        await Assert.That(box).IsNotNull();
        await Assert.That(box!.BorderStrokePt).IsGreaterThan(0f);
        await Assert.That(box.Lines.ToArray())
            .IsEquivalentTo(["2497.110 17:40", "System Y982283", "Earth Fleet battlecruiser, Quartermaster's office"]);

        var panel = doc.Sections.OfType<Box>().Single();
        var lines = panel.Contents.OfType<Text>().Single();
        await Assert.That(lines.Value).IsEqualTo(
            "2497.110 17:40\nSystem Y982283\nEarth Fleet battlecruiser, Quartermaster's office");
        await Assert.That(lines.Style!.LineHeight).IsEqualTo(1.22f);
    }

    [Test]
    public async Task Mapper_sets_plaintext_fences_as_a_document_sheet()
    {
        var md = """
            # Chapter 1

            He unfolded the slip.

            ```plaintext
            FROM: Port Authority
            TO: James

            Slip 14 until 18:00.
            ```

            ```text
            Berth confirmed.
            ```

            ```csharp
            var x = 1;
            ```
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            IncludeCover = false,
            IncludeToc = false,
        });

        var sheets = doc.Body.OfType<CodeBlock>().Where(block =>
            block.Language is "plaintext" or "text").ToArray();
        await Assert.That(sheets.Length).IsEqualTo(2);
        await Assert.That(sheets[0].Background).IsNull();
        await Assert.That(sheets[0].BorderStrokePt).IsGreaterThan(0f);
        await Assert.That(sheets[0].LineHeight).IsEqualTo(1.35f);
        await Assert.That(sheets[0].Lines.ToArray()).IsEquivalentTo(
            ["FROM: Port Authority", "TO: James", "", "Slip 14 until 18:00."]);
        await Assert.That(sheets[1].Lines.ToArray()).IsEquivalentTo(["Berth confirmed."]);

        var prose = doc.Sections.OfType<DocumentSection>()
            .SelectMany(section => section.Contents)
            .OfType<Code>()
            .Where(block => block.Language is "plaintext" or "text")
            .ToArray();
        await Assert.That(prose.Length).IsEqualTo(2);
        await Assert.That(prose[0].Source).IsEqualTo(
            string.Join(Environment.NewLine, ["FROM: Port Authority", "TO: James", "", "Slip 14 until 18:00."]));

        var listing = doc.Body.OfType<CodeBlock>().Single(block => block.Language == "csharp");
        await Assert.That(listing.Background).IsNotNull();
        await Assert.That(listing.Lines).Contains("var x = 1;");
    }

    [Test]
    public async Task Mapper_places_svg_and_mermaid_as_figures()
    {
        var dir = Path.Combine(Path.GetTempPath(), "md-fig-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(
            Path.Combine(dir, "mark.svg"),
            """<svg xmlns="http://www.w3.org/2000/svg" width="120" height="40"><rect width="120" height="40" fill="#224466"/></svg>""");
        try
        {
            var md = """
                Chart.

                ![Mark](mark.svg)

                ```mermaid
                flowchart LR
                  A --> B
                ```
                """;

            var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
            {
                IncludeCover = false,
                IncludeToc = false,
                SourceDirectory = dir,
            });

            var figures = doc.Body.OfType<ImageBlock>().ToArray();
            await Assert.That(figures.Length).IsEqualTo(2);
            await Assert.That(figures[0].WidthPt).IsGreaterThan(0f);
            await Assert.That(figures[0].HeightPt).IsGreaterThan(0f);
            await Assert.That(figures[1].Data!.Length).IsGreaterThan(figures[0].Data!.Length);
            await Assert.That(doc.Body.OfType<CodeBlock>().Any()).IsFalse();

            var semantic = doc.Sections.OfType<DocumentSection>()
                .SelectMany(section => section.Contents)
                .OfType<Image>()
                .ToArray();
            await Assert.That(semantic.Length).IsEqualTo(2);
            await Assert.That(semantic[0].Source).IsTypeOf<SvgImageSource>();
            await Assert.That(semantic[1].Source).IsTypeOf<SvgImageSource>();
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task Mapper_fits_tall_figures_inside_the_page_body()
    {
        var dir = Path.Combine(Path.GetTempPath(), "md-tall-fig-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(
            Path.Combine(dir, "tower.svg"),
            """<svg xmlns="http://www.w3.org/2000/svg" width="400" height="2000"><rect width="400" height="2000" fill="#224466"/></svg>""");
        try
        {
            var options = new MarkdownPagedExportOptions
            {
                IncludeCover = false,
                IncludeToc = false,
                SourceDirectory = dir,
            };
            var doc = MarkdownPagedDocumentMapper.FromMarkdown("![Tower](tower.svg)", options);
            var figure = doc.Body.OfType<ImageBlock>().Single();
            var bands = new PageSetup { Trim = options.Trim, Margin = options.Margin };
            var pageBody = options.Trim.Height.Points
                - options.Margin.Vertical.Points
                - bands.HeaderBand.Points
                - bands.FooterBand.Points;

            await Assert.That(figure.HeightPt).IsLessThanOrEqualTo(pageBody);
            await Assert.That(figure.WidthPt).IsGreaterThan(0f);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Test]
    public async Task Mapper_flattens_mermaid_css_colors_for_print()
    {
        var md = """
            ```mermaid
            timeline
                title Selected absolute history
                1993 : European Union forms
                2085 : Earth Union and EPA
            ```
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            IncludeCover = false,
            IncludeToc = false,
        });
        var figure = doc.Body.OfType<ImageBlock>().Single();
        var svg = Encoding.UTF8.GetString(figure.Data!);
        await Assert.That(svg.Contains("var(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(svg.Contains("color-mix(", StringComparison.OrdinalIgnoreCase)).IsFalse();
        await Assert.That(svg.Contains("#24292f", StringComparison.OrdinalIgnoreCase)).IsTrue();
    }

    [Test]
    public async Task Mapper_groups_plain_public_quotes_into_textbox()
    {
        var md = """
            # Chapter 112 - The Wizard
            > 2496.349
            > Centralis Omnis System
            > The Hub, Maintenance Corridor E-17, bulkhead 3

            Ryn rounded the corner.
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            Title = "Calypso",
            IncludeCover = false,
            IncludeToc = false,
        });

        var box = doc.Body.OfType<TextBoxBlock>().FirstOrDefault();
        await Assert.That(box).IsNotNull();
        await Assert.That(box!.Lines.ToArray())
            .IsEquivalentTo([
                "2496.349",
                "Centralis Omnis System",
                "The Hub, Maintenance Corridor E-17, bulkhead 3"]);
    }

    [Test]
    public async Task Mapper_textbook_warning_becomes_colored_textbox()
    {
        var md = """
            # Chapter 2 - Git
            > **Warning**: `git add .` stages everything.

            Prose continues.
            """;

        var textbook = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            Title = "Intro",
            UseTextbookChrome = true,
            EnableChapterDatelineBoxes = false,
        });
        var warning = textbook.Body.OfType<TextBoxBlock>().Single();
        await Assert.That(warning.Lines[0].StartsWith("Warning —", StringComparison.Ordinal)).IsTrue();
        await Assert.That(warning.AccentColor).IsEqualTo(DocumentColor.Parse("#e67e22"));
        await Assert.That(warning.Background).IsEqualTo(DocumentColor.Parse("#fef5e7"));

        var fiction = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            Title = "Intro",
            UseTextbookChrome = false,
        });
        await Assert.That(fiction.Body.OfType<TextBoxBlock>().Any()).IsFalse();
        await Assert.That(fiction.Body.OfType<ParagraphBlock>().Any(p =>
            p.Text.Contains("Warning", StringComparison.OrdinalIgnoreCase))).IsTrue();
    }

    [Test]
    public async Task Mapper_textbook_code_uses_accent_chrome_and_h4()
    {
        var md = """
            # Chapter
            #### Nested topic
            ```csharp
            Console.WriteLine("hi");
            ```
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            UseTextbookChrome = true,
            EnableChapterDatelineBoxes = false,
            ShowCodeLineNumbers = true,
            HighlightCode = true,
            Typography = new Typography { CodeFontFamily = "Consolas" },
        });

        await Assert.That(doc.Body.OfType<HeadingBlock>().Any(h => h.Level == 4)).IsTrue();
        var code = doc.Body.OfType<CodeBlock>().Single();
        await Assert.That(code.AccentBorderLeftPt).IsEqualTo(3f);
        await Assert.That(code.AccentColor).IsEqualTo(DocumentColor.Parse("#4a90e2"));
        await Assert.That(code.Background).IsEqualTo(DocumentColor.Parse("#f8f8f8"));
        await Assert.That(code.ShowLineNumbers).IsTrue();
        await Assert.That(code.StyledLines).IsNotNull();
        await Assert.That(code.StyledLines!.Count).IsEqualTo(1);
        await Assert.That(code.StyledLines[0].Spans.Any(s =>
            s.Text.Contains("Console", StringComparison.Ordinal)
            || s.Color == DocumentColor.Parse("#267f99")
            || s.Color == DocumentColor.Parse("#0550ae"))).IsTrue();
    }

    [Test]
    public async Task Highlighter_colors_csharp_keywords_strings_and_comments()
    {
        var lines = CodeSyntaxHighlighter.Highlight(
            """
            // note
            public class Foo { string s = "hi"; }
            """,
            "csharp");

        await Assert.That(lines.Count).IsEqualTo(2);
        await Assert.That(lines[0].Spans[0].Color).IsEqualTo(DocumentColor.Parse("#6a737d"));
        var joined = string.Concat(lines[1].Spans.Select(s => s.Text));
        await Assert.That(joined).Contains("public class Foo");
        await Assert.That(lines[1].Spans.Any(s => s.Text == "public" && s.Color == DocumentColor.Parse("#0550ae"))).IsTrue();
        await Assert.That(lines[1].Spans.Any(s => s.Text.Contains("\"hi\"", StringComparison.Ordinal) && s.Color == DocumentColor.Parse("#a31515"))).IsTrue();
    }

    [Test]
    public async Task Exporter_writes_multipage_pdf_bytes()
    {
        var longDoc = new MarkdownDocument()
            .WithHeader("Chapter 1 - Arrival")
            .With(new MarkdownParagraph().WithText(string.Join(' ', Enumerable.Repeat("harbor", 400))))
            .WithHeader("Chapter 2 - Manifest")
            .With(new MarkdownParagraph().WithText(string.Join(' ', Enumerable.Repeat("freight", 400))))
            .WithHeader("Chapter 3 - Departure")
            .With(new MarkdownParagraph().WithText(string.Join(' ', Enumerable.Repeat("tide", 400))));

        var bytes = MarkdownDocumentPdfExporter.ExportToBytes(longDoc, new MarkdownPagedExportOptions
        {
            Title = "Duckville Harbor",
            Subtitle = "A NearSol Freighter Chronicle",
            Series = "Calypso Tramp Stories",
            Author = "Novolis",
            IncludeCover = true,
            IncludeToc = true,
        });

        await Assert.That(bytes.Length).IsGreaterThan(1000);
        await Assert.That(bytes.Length).IsLessThan(80_000);
        await Assert.That(bytes[0]).IsEqualTo((byte)'%');
        await Assert.That(bytes[1]).IsEqualTo((byte)'P');
    }

    [Test]
    public async Task Mapper_applies_paragraph_and_heading_space_after_sections()
    {
        var md = """
            # Chapter 1 - Lunch Break

            First paragraph.

            Second paragraph.

            ***
            """;

        var doc = MarkdownPagedDocumentMapper.FromMarkdown(md, new MarkdownPagedExportOptions
        {
            Typography = new Typography
            {
                ParagraphSpacingPt = 8f,
                AfterLevel1SpacingPt = 10f,
                AfterHeadingSpacingPt = 6f,
            },
        });

        var heading = doc.Sections.OfType<DocumentSection>()
            .Single(section => section.Contents.OfType<Heading>().Any());
        await Assert.That(heading.Layout.SpaceAfter).IsEqualTo(10f);

        var paragraphs = doc.Sections.OfType<DocumentSection>()
            .Where(section => section.Contents.OfType<Text>().Any())
            .ToList();
        await Assert.That(paragraphs.Count).IsEqualTo(2);
        await Assert.That(paragraphs.All(section => section.Layout.SpaceAfter == 8f)).IsTrue();

        var scene = doc.Sections.OfType<DocumentSection>()
            .Single(section => section.Contents.OfType<Rule>().Any());
        await Assert.That(scene.Layout.SpaceAfter).IsEqualTo(8f);
    }

    [Test]
    public async Task Mapper_keeps_list_items_together_and_flattens_inline_markup()
    {
        var doc = MarkdownPagedDocumentMapper.FromMarkdown("""
            # Station

            - **Type:** Mid-tier [orbital station](duckville.md)
            - **[Bridge](bridge.md)** notes
            - **Function:** Repair
            """);

        var lists = doc.Sections.OfType<DocumentSection>()
            .SelectMany(static section => section.Contents.OfType<Text>())
            .Where(static text => text.Value.Contains('•', StringComparison.Ordinal))
            .ToArray();
        await Assert.That(lists.Length).IsEqualTo(1);
        await Assert.That(lists[0].Value).IsEqualTo("• Type: Mid-tier orbital station\n• Bridge notes\n• Function: Repair");
        await Assert.That(lists[0].Value).DoesNotContain("**");
        await Assert.That(lists[0].Value).DoesNotContain("](");
    }

    [Test]
    public async Task Mapper_keeps_heading_levels_through_six()
    {
        var doc = MarkdownPagedDocumentMapper.FromMarkdown("""
            # Politics

            ## Factions

            ### Galactic Confederation

            #### Law

            ##### Guardianship

            ###### Scope
            """);

        var headings = doc.Sections.OfType<DocumentSection>()
            .SelectMany(static section => section.Contents.OfType<Heading>())
            .Select(static heading => (heading.Value, heading.Level))
            .ToArray();
        await Assert.That(headings).IsEquivalentTo(
        [
            ("Politics", 1),
            ("Factions", 2),
            ("Galactic Confederation", 3),
            ("Law", 4),
            ("Guardianship", 5),
            ("Scope", 6),
        ]);
    }

    [Test]
    public async Task Mapper_starts_each_later_chapter_on_a_new_page()
    {
        var doc = MarkdownPagedDocumentMapper.FromMarkdown("""
            # One

            Alpha.

            # Two

            Beta.
            """);

        await Assert.That(doc.Sections.OfType<PageBreakSection>().Count()).IsEqualTo(1);
    }
}
