<!-- novolis-pkg-brand:start -->
[![Novolis](https://raw.githubusercontent.com/Novolis-Platform/.github/main/brand/logo-icon.png)](https://novolis-platform.github.io/.github/novolis-markup/)

[Novolis](https://github.com/Novolis-Platform) · [Docs](https://novolis-platform.github.io/.github/novolis-markup/) · [Source](https://github.com/Novolis-Platform/novolis-markup)
<!-- novolis-pkg-brand:end -->

# Novolis.Markup.Markdown.Site

Markdown site factory that understands page relationships, emits GitHub-relative navigation, and writes comparable HTML.

## Install

```bash
dotnet add package Novolis.Markup.Markdown.Site
```

**Prerequisites:** [.NET 11 SDK](https://dotnet.microsoft.com/download) (`net11.0`).

## Quick start

```csharp
using Novolis.Markup.Markdown;

var site = MarkdownSite.Create("Calypso Cycle CAD");
site.Media("calypso/drawings/018-sheet.png", sheetPath);
site.Media("calypso/bridge/port.png", viewPath);
site.Section("calypso", "Calypso", calypso =>
{
    calypso.Section("drawings", "Drawings", drawings =>
    {
        drawings.Page("bridge", "Bridge", md => md
            .Pair(
                "Drawing", "calypso/drawings/018-sheet.png",
                "Section render", "calypso/bridge/port.png")
            .Related("calypso/studies"));
    });
});

site.Write("out/cad-site");
```

A page body is an `IMarkdownDocument` or a factory expression. `Write` replaces the previous output directory. Markdown links stay relative so the tree works on GitHub from `README.md`. HTML pages sit beside the markdown and use the same hierarchy.

## Related packages

| Package | When to use |
|---------|-------------|
| `Novolis.Markup.Markdown` | Build one markdown document |
| `Novolis.Markup.Markdown.Rendering` | Render one markdown document to HTML |
| `Novolis.Markup.Markdown.Documents` | Print markdown to PDF |

## More documentation

- [Getting started](https://github.com/Novolis-Platform/novolis-markup/blob/main/docs/getting-started.md)
- [Design](https://github.com/Novolis-Platform/novolis-markup/blob/main/docs/design.md)
- [Novolis.Markup.Markdown README](https://github.com/Novolis-Platform/novolis-markup/blob/main/src/Novolis.Markup.Markdown/README.md)

## Support

Pre-release platform package; API may evolve with Novolis governance releases.
