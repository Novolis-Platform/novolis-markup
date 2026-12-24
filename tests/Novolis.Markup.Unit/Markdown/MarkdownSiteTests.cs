namespace Novolis.Markup.Markdown.Tests;

public sealed class MarkdownSiteTests
{
    [Test]
    public async Task Write_EmitsGitHubRelativeNavigationAndPair()
    {
        using var workspace = new TempDir();
        var sheet = workspace.WriteBytes("sheet.png", TinyPng);
        var view = workspace.WriteBytes("view.png", TinyPng);

        var site = MarkdownSite.Create("Calypso Cycle CAD");
        site.Media("calypso/drawings/018-sheet.png", sheet);
        site.Media("calypso/bridge/port.png", view);
        site.Section("calypso", "Calypso", calypso =>
        {
            calypso.Page("studies", "Ship studies", md => md
                .Figure("Bow", "calypso/drawings/018-sheet.png"));
            calypso.Section("drawings", "Drawings", drawings =>
            {
                drawings.Page("bridge", "Bridge", md => md
                    .Pair(
                        "Drawing", "calypso/drawings/018-sheet.png",
                        "Section render", "calypso/bridge/port.png")
                    .Related("calypso/studies"));
                drawings.Page("hold", "Hold", new MarkdownDocument()
                    .WithParagraph(new MarkdownParagraph().WithText("Hold notes.")));
            });
        });

        var output = Path.Combine(workspace.Path, "site");
        var result = site.Write(output);

        var bridge = await File.ReadAllTextAsync(Path.Combine(output, "calypso", "drawings", "bridge.md"));
        await Assert.That(bridge).Contains("[Calypso Cycle CAD](../../README.md)");
        await Assert.That(bridge).Contains("[Calypso](../README.md)");
        await Assert.That(bridge).Contains("[Drawings](README.md)");
        await Assert.That(bridge).Contains("![Drawing](018-sheet.png)");
        await Assert.That(bridge).Contains("![Section render](../bridge/port.png)");
        await Assert.That(bridge).Contains("[Ship studies](../studies.md)");
        await Assert.That(bridge).Contains("[Next: Hold](hold.md)");
        await Assert.That(bridge).DoesNotContain("\\");
        await Assert.That(bridge).DoesNotContain("](/");

        var html = await File.ReadAllTextAsync(Path.Combine(output, "calypso", "drawings", "bridge.html"));
        await Assert.That(html).Contains("href=\"../../index.html\"");
        await Assert.That(html).Contains("href=\"../index.html\"");
        await Assert.That(html).Contains("src=\"018-sheet.png\"");
        await Assert.That(html).Contains("src=\"../bridge/port.png\"");
        await Assert.That(File.Exists(Path.Combine(output, "index.html"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, "README.md"))).IsTrue();
        await Assert.That(result.MarkdownFiles).Contains("calypso/drawings/bridge.md");
    }

    [Test]
    public async Task Write_ReplacesPreviousEmit()
    {
        using var workspace = new TempDir();
        var output = Path.Combine(workspace.Path, "site");

        var first = MarkdownSite.Create("First");
        first.Page("keep", "Keep", md => md.WithHeader("Keep", 2));
        first.Page("gone", "Gone", md => md.WithHeader("Gone", 2));
        first.Write(output);
        await Assert.That(File.Exists(Path.Combine(output, "gone.md"))).IsTrue();

        var second = MarkdownSite.Create("Second");
        second.Page("keep", "Keep", document => document.WithHeader("Keep", 2));
        second.Write(output);

        await Assert.That(File.Exists(Path.Combine(output, "keep.md"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, "gone.md"))).IsFalse();
        await Assert.That(File.Exists(Path.Combine(output, "gone.html"))).IsFalse();
        var readme = await File.ReadAllTextAsync(Path.Combine(output, "README.md"));
        await Assert.That(readme).Contains("# Second");
        await Assert.That(readme).DoesNotContain("Gone");
    }

    [Test]
    public async Task Write_CopiesMediaFromRootAndKeepsGitHubPaths()
    {
        using var workspace = new TempDir();
        var mediaRoot = Path.Combine(workspace.Path, "media");
        Directory.CreateDirectory(Path.Combine(mediaRoot, "stations", "hub"));
        await File.WriteAllBytesAsync(Path.Combine(mediaRoot, "stations", "hub", "iso.png"), TinyPng);

        var site = MarkdownSite.Create("Stations");
        site.MediaRoot(mediaRoot);
        site.Page("hub", "Hub", md => md.Figure("Iso", "stations/hub/iso.png"));
        var output = Path.Combine(workspace.Path, "site");
        site.Write(output);

        await Assert.That(File.Exists(Path.Combine(output, "stations", "hub", "iso.png"))).IsTrue();
        var page = await File.ReadAllTextAsync(Path.Combine(output, "hub.md"));
        await Assert.That(page).Contains("![Iso](stations/hub/iso.png)");
    }

    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8/5+hHgAHggJ/PchI7wAAAABJRU5ErkJggg==");

    private sealed class TempDir : IDisposable
    {
        public TempDir()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "novolis-md-site-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public string WriteBytes(string name, byte[] bytes)
        {
            var file = System.IO.Path.Combine(Path, name);
            File.WriteAllBytes(file, bytes);
            return file;
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}
