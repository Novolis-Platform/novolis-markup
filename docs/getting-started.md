# Getting started

**novolis-markup** provides fluent builders for GitHub-flavored Markdown and Mermaid diagram syntax on .NET 11.

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)

## Install

Pick one or both packages:

```bash
dotnet add package Novolis.Markup.Markdown
dotnet add package Novolis.Markup.Mermaid
```

## Markdown quick start

```csharp
using Novolis.Markup.Markdown;

var doc = new MarkdownDocument()
    .WithHeader("Hello", MarkdownHeaderLevel.H1)
    .WithParagraph(new MarkdownParagraph().WithText("Build docs in code."))
    .WithUnorderedList("First", "Second");

string markdown = doc.ToString();
string html = doc.ToHtml();
```

## Markdown site quick start

```csharp
using Novolis.Markup.Markdown;

var site = MarkdownSite.Create("Product notes");
site.Page("overview", "Overview", md => md.WithHeader("Overview", 2));
site.Write("out/notes");
```

## Mermaid quick start

```csharp
using Novolis.Markup.Mermaid;

var flowchart = new Flowchart(Direction.LeftToRight);
var a = new Node("Start");
var b = new Node("End");
flowchart.AddNode(a);
flowchart.AddNode(b);
flowchart.AddLink(new Link(a, b));

string mermaid = flowchart.GetMermaidString();
```

Render the returned text with [Mermaid](https://mermaid.js.org/), or display it in Avalonia via `Novolis.Avalonia.Mermaid` (`MermaidControl`).

## See also

- [Design](design.md)
- [Release](release.md)
- [Novolis.Markup.Markdown README](../src/Novolis.Markup.Markdown/README.md)
- [Novolis.Markup.Mermaid README](../src/Novolis.Markup.Mermaid/README.md)
