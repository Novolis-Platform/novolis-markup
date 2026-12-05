using System.Globalization;

namespace Novolis.Markup.Mermaid;

internal static class MermaidTimelineTypedParser
{
    internal static Timeline Parse(IReadOnlyList<string> body)
    {
        var title = "Timeline";
        var timeline = new Timeline(title);
        Section? section = null;
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (TryTitle(ref title, ref timeline, line))
                continue;
            if (TrySection(ref section, timeline, line))
                continue;
            TryEvent(section, timeline, line);
        }

        return timeline;
    }

    private static bool TryTitle(ref string title, ref Timeline timeline, string line)
    {
        if (!line.StartsWith("title ", StringComparison.Ordinal))
            return false;
        title = line["title ".Length..].Trim();
        timeline = new Timeline(title);
        return true;
    }

    private static bool TrySection(ref Section? section, Timeline timeline, string line)
    {
        if (!line.StartsWith("section ", StringComparison.Ordinal))
            return false;
        section = new Section(line["section ".Length..].Trim());
        timeline.AddSection(section);
        return true;
    }

    private static void TryEvent(Section? section, Timeline timeline, string line)
    {
        var colon = line.IndexOf(':');
        if (colon <= 0)
            return;

        var left = line[..colon].Trim();
        var right = line[(colon + 1)..].Trim();
        var ev = DateTime.TryParse(left, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
            ? new Event(right, dt)
            : new Event(right, DateTime.UnixEpoch);
        if (section is not null)
            section.AddEvent(ev);
        else
            timeline.AddEvent(ev);
    }
}