# Release

Packages publish from this repo to GitHub Packages on merge to `main`.

See the [Novolis release policy](https://github.com/Novolis-Platform/novolis-governance/blob/main/docs/release-policy.md) for versioning (`2027.0.*`), feed configuration, and consumer `nuget.config` setup.

## Packages

| Package | Project |
|---------|---------|
| `Novolis.Markup.Markdown` | `src/Novolis.Markup.Markdown` |
| `Novolis.Markup.Mermaid` | `src/Novolis.Markup.Mermaid` |
| `Novolis.Markup.Manuscript` | `src/Novolis.Markup.Manuscript` |
| `Novolis.Markup.Markdown.Rendering` | `src/Novolis.Markup.Markdown.Rendering` |
| `Novolis.Markup.Markdown.Site` | `src/Novolis.Markup.Markdown.Site` |
| `Novolis.Markup.Markdown.Mermaid.Rendering` | `src/Novolis.Markup.Markdown.Mermaid.Rendering` |

## Local validation

```bash
dotnet build Novolis.Markup.slnx
dotnet test Novolis.Markup.slnx
```

Documentation completeness is gated by `build/.novolis-documentation-complete` and strict XML doc builds in CI.
