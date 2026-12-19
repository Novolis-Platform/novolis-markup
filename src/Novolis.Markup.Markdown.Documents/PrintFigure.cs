using System.Text;
using Novolis.Documents;
using SkiaSharp;
using Svg.Skia;

namespace Novolis.Markup.Markdown.Documents;

/// <summary>Loads a local raster or SVG and sizes it to the print page.</summary>
static class PrintFigure
{
    const int MaximumBytes = 16 * 1024 * 1024;

    internal static bool TryLoad(string? url, string? sourceDirectory, out byte[] bytes, out bool svg)
    {
        bytes = [];
        svg = false;
        var path = Resolve(url, sourceDirectory);
        if (path is null)
            return false;

        var info = new FileInfo(path);
        if (info.Length is <= 0 or > MaximumBytes)
            return false;

        bytes = File.ReadAllBytes(path);
        svg = path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) || LooksLikeSvg(bytes);
        return bytes.Length > 0;
    }

    internal static bool TrySize(byte[] bytes, bool svg, float maxWidthPt, float maxHeightPt, out float widthPt, out float heightPt)
    {
        widthPt = 0f;
        heightPt = 0f;
        if (!TryNaturalSize(bytes, svg, out var naturalWidth, out var naturalHeight))
            return false;

        var scale = 1f;
        if (naturalWidth > maxWidthPt)
            scale = maxWidthPt / naturalWidth;
        if (naturalHeight * scale > maxHeightPt)
            scale = maxHeightPt / naturalHeight;

        widthPt = System.Math.Max(1f, naturalWidth * scale);
        heightPt = System.Math.Max(1f, naturalHeight * scale);
        return true;
    }

    internal static ImageBlock Block(byte[] bytes, bool svg, float widthPt, float heightPt, ContentOrigin? origin) =>
        new()
        {
            Data = bytes,
            WidthPt = widthPt,
            HeightPt = heightPt,
            Origin = origin,
            Path = svg ? "figure.svg" : null,
        };

    static bool TryNaturalSize(byte[] bytes, bool svg, out float widthPt, out float heightPt)
    {
        widthPt = 0f;
        heightPt = 0f;
        if (svg)
        {
            using var document = new SKSvg();
            using var stream = new MemoryStream(bytes);
            if (document.Load(stream) is null || document.Picture is not { } picture)
                return false;
            var bounds = picture.CullRect;
            if (bounds.Width <= 0f || bounds.Height <= 0f)
                return false;
            widthPt = bounds.Width;
            heightPt = bounds.Height;
            return true;
        }

        using var bitmap = SKBitmap.Decode(bytes);
        if (bitmap is null || bitmap.Width <= 0 || bitmap.Height <= 0)
            return false;
        widthPt = bitmap.Width * 72f / 96f;
        heightPt = bitmap.Height * 72f / 96f;
        return true;
    }

    static string? Resolve(string? url, string? sourceDirectory)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;
        if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return null;

        var trimmed = url.Trim().Trim('<', '>');
        var hash = trimmed.IndexOf('#');
        if (hash >= 0)
            trimmed = trimmed[..hash];
        if (trimmed.Length == 0)
            return null;

        string path;
        if (Path.IsPathRooted(trimmed))
            path = Path.GetFullPath(trimmed);
        else if (string.IsNullOrWhiteSpace(sourceDirectory))
            return null;
        else
            path = Path.GetFullPath(Path.Combine(sourceDirectory, trimmed.Replace('/', Path.DirectorySeparatorChar)));

        return File.Exists(path) ? path : null;
    }

    static bool LooksLikeSvg(byte[] bytes)
    {
        var length = System.Math.Min(bytes.Length, 256);
        var head = Encoding.UTF8.GetString(bytes, 0, length);
        return head.Contains("<svg", StringComparison.OrdinalIgnoreCase);
    }
}
