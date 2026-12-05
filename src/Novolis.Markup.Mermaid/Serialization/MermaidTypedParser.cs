using System.Globalization;
using System.Text.RegularExpressions;

namespace Novolis.Markup.Mermaid;

/// <summary>Reconstructs typed builders from Mermaid source. Falls back to <see langword="null"/> on failure.</summary>
static class MermaidTypedParser
{
    public static IMermaidable? Parse(MermaidDiagramKind kind, string header, IReadOnlyList<string> body)
    {
        try
        {
            return kind switch
            {
                MermaidDiagramKind.Flowchart => MermaidFlowchartTypedParser.Parse(header, body),
                MermaidDiagramKind.Sequence => ParseSequence(body),
                MermaidDiagramKind.Class => MermaidClassTypedParser.Parse(body),
                MermaidDiagramKind.State => ParseState(body),
                MermaidDiagramKind.Er => MermaidErTypedParser.Parse(body),
                MermaidDiagramKind.Journey => MermaidJourneyTypedParser.Parse(body),
                MermaidDiagramKind.Gantt => MermaidGanttTypedParser.Parse(body),
                MermaidDiagramKind.Pie => MermaidPieTypedParser.Parse(header, body),
                MermaidDiagramKind.Quadrant => MermaidQuadrantTypedParser.Parse(body),
                MermaidDiagramKind.Requirement => MermaidRequirementTypedParser.Parse(body),
                MermaidDiagramKind.GitGraph => ParseGitGraph(body),
                MermaidDiagramKind.Mindmap => ParseMindmap(body),
                MermaidDiagramKind.Timeline => MermaidTimelineTypedParser.Parse(body),
                MermaidDiagramKind.Sankey => ParseSankey(body),
                MermaidDiagramKind.XyChart => MermaidXyChartTypedParser.Parse(header, body),
                MermaidDiagramKind.Block => ParseBlock(body),
                MermaidDiagramKind.Architecture => ParseArchitecture(body),
                MermaidDiagramKind.C4 => ParseC4(header, body),
                MermaidDiagramKind.Packet => ParsePacket(body),
                MermaidDiagramKind.Radar => MermaidRadarTypedParser.Parse(body),
                MermaidDiagramKind.Treemap => ParseTreemap(body),
                MermaidDiagramKind.Kanban => ParseKanban(body),
                MermaidDiagramKind.Venn => ParseVenn(body),
                MermaidDiagramKind.TreeView => ParseTreeView(body),
                MermaidDiagramKind.Ishikawa => ParseIshikawa(body),
                MermaidDiagramKind.UseCase => ParseUseCase(body),
                MermaidDiagramKind.Wardley => ParseWardley(body),
                MermaidDiagramKind.Cynefin => MermaidCynefinTypedParser.Parse(body),
                MermaidDiagramKind.Railroad => ParseRailroad(header, body),
                MermaidDiagramKind.EventModeling => ParseEventModeling(body),
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }

    static SequenceDiagram ParseSequence(IReadOnlyList<string> body)
    {
        var diagram = new SequenceDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("participant ", StringComparison.Ordinal) || line.StartsWith("actor ", StringComparison.Ordinal))
            {
                var asActor = line.StartsWith("actor ", StringComparison.Ordinal);
                var rest = line[(asActor ? 6 : 12)..].Trim();
                var aliasIdx = rest.IndexOf(" as ", StringComparison.Ordinal);
                if (aliasIdx > 0)
                    diagram.AddParticipant(rest[..aliasIdx].Trim(), rest[(aliasIdx + 4)..].Trim(), asActor);
                else
                    diagram.AddParticipant(rest, asActor: asActor);
                continue;
            }

            diagram.AddStatement(line);
        }

        return diagram;
    }

    static StateDiagram ParseState(IReadOnlyList<string> body)
    {
        var diagram = new StateDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            diagram.AddStatement(line);
        }

        return diagram;
    }

    static GitGraph ParseGitGraph(IReadOnlyList<string> body)
    {
        var graph = new GitGraph();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            graph.AddStatement(line);
        }

        return graph;
    }

    static Mindmap ParseMindmap(IReadOnlyList<string> body)
    {
        var rows = MermaidIndentedRows.FromBody(body);
        if (rows.Count == 0)
            return new Mindmap("Root");
        var map = new Mindmap(MermaidTypedParseCommon.UnwrapMindmap(rows[0].Text));
        var stack = new List<(int Indent, MindmapNode Node)> { (rows[0].Indent, map.Root) };
        for (var i = 1; i < rows.Count; i++)
        {
            var (indent, text) = rows[i];
            while (stack.Count > 1 && indent <= stack[^1].Indent)
                stack.RemoveAt(stack.Count - 1);
            var child = stack[^1].Node.AddChild(MermaidTypedParseCommon.UnwrapMindmap(text));
            stack.Add((indent, child));
        }

        return map;
    }

    static Sankey ParseSankey(IReadOnlyList<string> body)
    {
        var sankey = new Sankey();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            var parts = line.Split(',');
            if (parts.Length >= 3 && double.TryParse(parts[^1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                sankey.AddLink(parts[0].Trim(), string.Join(',', parts[1..^1]).Trim(), value);
        }

        return sankey;
    }

    static BlockDiagram ParseBlock(IReadOnlyList<string> body)
    {
        var columns = 1;
        var block = new BlockDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("columns ", StringComparison.Ordinal) && int.TryParse(line["columns ".Length..].Trim(), out var n))
            {
                block = new BlockDiagram(n);
                columns = n;
                continue;
            }

            _ = columns;
            block.AddStatement(line);
        }

        return block;
    }

    static ArchitectureDiagram ParseArchitecture(IReadOnlyList<string> body)
    {
        var diagram = new ArchitectureDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            diagram.AddStatement(line);
        }

        return diagram;
    }

    static C4Diagram ParseC4(string header, IReadOnlyList<string> body)
    {
        var kind = header.Trim().Split(' ')[0].ToLowerInvariant() switch
        {
            "c4container" => C4Kind.Container,
            "c4component" => C4Kind.Component,
            "c4dynamic" => C4Kind.Dynamic,
            "c4deployment" => C4Kind.Deployment,
            _ => C4Kind.Context,
        };
        var title = "C4";
        var pending = new List<string>();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("title ", StringComparison.Ordinal))
                title = line["title ".Length..].Trim();
            else
                pending.Add(line);
        }

        var diagram = new C4Diagram(kind, title);
        foreach (var line in pending)
            diagram.AddStatement(line);
        return diagram;
    }

    static PacketDiagram ParsePacket(IReadOnlyList<string> body)
    {
        string? title = null;
        var fields = new List<(int Start, int End, string Label)>();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("title ", StringComparison.Ordinal))
            {
                title = line["title ".Length..].Trim();
                continue;
            }

            var m = Regex.Match(line, @"^(\d+)\s*-\s*(\d+)\s*:\s*""?(.*?)""?$");
            if (m.Success)
                fields.Add((int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), m.Groups[3].Value));
        }

        var packet = new PacketDiagram(title);
        foreach (var f in fields)
            packet.AddField(f.Start, f.End, f.Label);
        return packet;
    }

    static Treemap ParseTreemap(IReadOnlyList<string> body)
    {
        var map = new Treemap();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            var parts = line.Split(':', 2);
            if (parts.Length == 2 && double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                map.AddLeaf(MermaidTypedParseCommon.Unquote(parts[0].Trim()), value);
        }

        return map;
    }

    static Kanban ParseKanban(IReadOnlyList<string> body)
    {
        var kanban = new Kanban();
        KanbanColumn? column = null;
        foreach (var raw in body)
        {
            if (MermaidSourceReader.IsComment(raw) || string.IsNullOrWhiteSpace(raw))
                continue;
            var indent = MermaidSourceReader.Indent(raw);
            var text = raw.Trim();
            if (indent == 0 || column is null)
            {
                var m = Regex.Match(text, @"^(\S+)\[(.+)\]$");
                if (m.Success)
                {
                    column = new KanbanColumn(m.Groups[1].Value, m.Groups[2].Value);
                    kanban.AddColumn(column);
                }
                else
                {
                    column = new KanbanColumn(text, text);
                    kanban.AddColumn(column);
                }

                continue;
            }

            column.AddTicket(text);
        }

        return kanban;
    }

    static VennDiagram ParseVenn(IReadOnlyList<string> body)
    {
        var venn = new VennDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            var set = Regex.Match(line, @"^set\s+(\S+)\[""([^""]+)""\]$");
            if (set.Success)
            {
                venn.AddSet(set.Groups[1].Value, set.Groups[2].Value);
                continue;
            }

            var union = Regex.Match(line, @"^union\s+(\S+),\s*(\S+)\[""([^""]+)""\]$");
            if (union.Success)
                venn.AddUnion(union.Groups[1].Value, union.Groups[2].Value, union.Groups[3].Value);
        }

        return venn;
    }

    static TreeView ParseTreeView(IReadOnlyList<string> body)
    {
        var rows = MermaidIndentedRows.FromBody(body);
        if (rows.Count == 0)
            return new TreeView("Root");
        var tree = new TreeView(rows[0].Text);
        var stack = new List<(int Indent, TreeViewNode Node)> { (rows[0].Indent, tree.Root) };
        for (var i = 1; i < rows.Count; i++)
        {
            var (indent, text) = rows[i];
            while (stack.Count > 1 && indent <= stack[^1].Indent)
                stack.RemoveAt(stack.Count - 1);
            var child = stack[^1].Node.AddChild(text);
            stack.Add((indent, child));
        }

        return tree;
    }

    static IshikawaDiagram ParseIshikawa(IReadOnlyList<string> body)
    {
        var rows = MermaidIndentedRows.FromBody(body);
        if (rows.Count == 0)
            return new IshikawaDiagram("Problem");
        var diagram = new IshikawaDiagram(rows[0].Text);
        var stack = new List<(int Indent, IshikawaNode Node)> { (rows[0].Indent, diagram.Root) };
        for (var i = 1; i < rows.Count; i++)
        {
            var (indent, text) = rows[i];
            while (stack.Count > 1 && indent <= stack[^1].Indent)
                stack.RemoveAt(stack.Count - 1);
            var child = stack[^1].Node.AddCause(text);
            stack.Add((indent, child));
        }

        return diagram;
    }

    static UseCaseDiagram ParseUseCase(IReadOnlyList<string> body)
    {
        var diagram = new UseCaseDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("direction ", StringComparison.Ordinal))
            {
                diagram.Direction(MermaidTypedParseCommon.ParseDirection(line["direction ".Length..].Trim()));
                continue;
            }

            diagram.AddStatement(line);
        }

        return diagram;
    }

    static WardleyMap ParseWardley(IReadOnlyList<string> body)
    {
        var map = new WardleyMap();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("title ", StringComparison.Ordinal))
            {
                map.Title(line["title ".Length..].Trim());
                continue;
            }

            if (line.StartsWith("size ", StringComparison.Ordinal))
            {
                var nums = Regex.Matches(line, @"\d+");
                if (nums.Count >= 2)
                    map.Size(int.Parse(nums[0].Value, CultureInfo.InvariantCulture), int.Parse(nums[1].Value, CultureInfo.InvariantCulture));
                continue;
            }

            map.AddStatement(line);
        }

        return map;
    }

    static RailroadDiagram ParseRailroad(string header, IReadOnlyList<string> body)
    {
        string? title = null;
        var rules = new List<string>();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            if (line.StartsWith("title ", StringComparison.Ordinal))
                title = MermaidTypedParseCommon.Unquote(line["title ".Length..].Trim());
            else
                rules.Add(line);
        }

        var diagram = new RailroadDiagram(RailroadDiagram.FromHeader(header), title);
        foreach (var rule in rules)
            diagram.Rule(rule);
        return diagram;
    }

    static EventModelingDiagram ParseEventModeling(IReadOnlyList<string> body)
    {
        var diagram = new EventModelingDiagram();
        foreach (var raw in body)
        {
            var line = MermaidSourceReader.Meaningful(raw);
            if (line is null)
                continue;
            diagram.AddStatement(line);
        }

        return diagram;
    }

}
