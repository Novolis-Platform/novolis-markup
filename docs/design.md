# Design

## Purpose

Programmatic construction of **Markdown** and **Mermaid** text without templates or string concatenation scattered through application code. The libraries migrated from [Frank.Markdown](https://github.com/frankhaugen/Frank.Markdown) and [Frank.Mermaid](https://github.com/frankhaugen/Frank.Mermaid) (wave 10).

## Packages

| Package | Responsibility |
|---------|----------------|
| `Novolis.Markup.Markdown` | Section-based GFM documents (headers, lists, tables, alerts, code blocks) and optional HTML export |
| `Novolis.Markup.Markdown.Rendering` | Themed HTML documents / file export via Novolis Markdown |
| `Novolis.Markup.Markdown.Site` | Markdown site factory with GitHub-relative navigation and comparable HTML |
| `Novolis.Markup.Markdown.Documents` | Markdown → semantic `Document` / PDF via Documents.Skia |
| `Novolis.Markup.Mermaid` | Diagram builders (flowchart, sequence, class, state, ER, gantt, mindmap, C4, and more) emitting Mermaid source |

UI hosts (`Novolis.Avalonia.Markdown` / `.Mermaid`, `Novolis.Maui.Markdown` / `.Mermaid`) live in **novolis-avalonia** and **novolis-maui**. Use `Novolis.Markup.Markdown.Documents` / `novolis-mdpdf` for PDF — not QuestPDF.

There is no shared runtime dependency between Markdown and Mermaid; reference only what you need.

## Markdown model

- **`IMarkdownDocument`** — ordered collection of **`IMarkdownSection`** instances, plus a **`MarkdownFrontMatter`** block.
- **`MarkdownFrontMatter`** — YAML-style front matter between opening and closing `---` fences (`Title`, `Tags`, and any other `Key: value` field). `Parse` reads it; `ToString` writes it back. It is not a body section.
- **`MarkdownDocument`** — mutable builder with `With(...)` / `WithFrontMatter(...)` chaining and `Parse` for simple imports.
- **Extension methods** on `IMarkdownDocument` — convenience `WithHeader`, `WithTable<T>`, etc.
- **`EnumerableExtensions.ToMarkdownTable<T>`** — reflects public properties into pipe tables.

HTML output uses embedded GitHub-flavored CSS constants (`GithubMarkdownCss`).

## Mermaid model

- **`IMermaidable`** — stable `Hash` id plus `GetBuilder()` / `GetMermaidString()`.
- **`IndentedStringBuilder`** — indentation-aware emission shared by diagram types.
- **`MermaidDiagramKind`** — catalog of supported diagram families.
- **`MermaidDocument` / `MermaidJson`** — parse Mermaid source (and optional YAML front matter) back into typed builders; JSON is a lossless envelope around that source.
- **Flowchart** — nodes, links, subgraphs, delimiter shapes, and named shapes (`A@{ shape: docs, label: "…" }`).
- Other diagram types (sequence, class, state, ER, gantt, mindmap, C4, Ishikawa, use case, Wardley, Cynefin, railroad, event modeling, …) follow the same builder pattern under their folders.

Reflection-based **class diagrams** live in `Novolis.CodeGen.Reflection.ClassDiagram` ([novolis-codegen](https://github.com/Novolis-Platform/novolis-codegen)), not in this repo.

Avalonia rendering: `Novolis.Avalonia.Mermaid` (`MermaidControl`) in **novolis-avalonia**.

## Documentation policy

Public API is documented with XML comments (`GenerateDocumentationFile`, strict CS1591). Package READMEs ship on NuGet via `PackageReadmeFile`.
