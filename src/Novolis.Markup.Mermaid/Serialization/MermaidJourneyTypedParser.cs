namespace Novolis.Markup.Mermaid;

internal static class MermaidJourneyTypedParser
{
    internal static Journey Parse(IReadOnlyList<string> body)
    {
        var title = "Journey";
        JourneySection? current = null;
        var journey = new Journey(title);
        var built = false;
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (TryTitle(ref title, ref journey, ref built, line))
                continue;
            if (TrySection(ref current, journey, line))
                continue;
            TryTask(current, line);
        }

        return built || journey is not null ? journey : new Journey(title);
    }

    private static bool TryTitle(ref string title, ref Journey journey, ref bool built, string line)
    {
        if (!line.StartsWith("title ", StringComparison.Ordinal))
            return false;
        title = line["title ".Length..].Trim();
        journey = new Journey(title);
        built = true;
        return true;
    }

    private static bool TrySection(ref JourneySection? current, Journey journey, string line)
    {
        if (!line.StartsWith("section ", StringComparison.Ordinal))
            return false;
        current = new JourneySection(line["section ".Length..].Trim());
        journey.AddSection(current);
        return true;
    }

    private static void TryTask(JourneySection? current, string line)
    {
        var colon = line.LastIndexOf(':');
        if (colon <= 0 || current is null)
            return;

        var label = line[..colon].Trim();
        var rest = line[(colon + 1)..].Split(':', 2);
        if (rest.Length != 2 || !int.TryParse(rest[0].Trim(), out var score))
            return;

        current.AddTask(
            label,
            score,
            rest[1].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
    }
}