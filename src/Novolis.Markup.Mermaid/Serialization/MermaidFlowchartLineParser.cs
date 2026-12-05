using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

internal static class MermaidFlowchartLineParser
{
    internal static bool TryParseNamedShape(string line, out Node node)
    {
        node = null!;
        var m = Regex.Match(line, @"^(\S+)@\{\s*shape:\s*([^,]+),\s*label:\s*""([^""]*)""\s*\}$");
        if (!m.Success)
            return false;
        node = Node.NamedShape(m.Groups[1].Value, m.Groups[2].Value.Trim(), m.Groups[3].Value);
        return true;
    }

    internal static bool TryParseNode(string line, out Node node)
    {
        node = null!;
        var m = Regex.Match(line, @"^([A-Za-z0-9_]+)(\S.*)$");
        if (!m.Success)
            return false;
        var id = m.Groups[1].Value;
        var rest = m.Groups[2].Value.Trim();
        if (!ShapeExtensions.TryUnwrap(rest, out var label, out var shape))
            return false;
        node = Node.Named(id, MermaidTypedParseCommon.Unquote(label), shape);
        return true;
    }

    internal static bool TryParseLink(string line, out Link link)
    {
        link = null!;
        var m = Regex.Match(line, @"^(\S+)\s+(--+>|=+>|-\.+>)\s*(?:\|([^|]+)\|)?\s*(\S+)$");
        if (!m.Success)
        {
            m = Regex.Match(line, @"^(\S+)\s+(--+>|=+>|-\.+>)\s+(\S+)$");
            if (!m.Success)
                return false;
            link = new Link(m.Groups[1].Value, m.Groups[3].Value);
            return true;
        }

        link = new Link(
            m.Groups[1].Value,
            m.Groups[4].Value,
            string.IsNullOrWhiteSpace(m.Groups[3].Value) ? null : m.Groups[3].Value);
        return true;
    }
}