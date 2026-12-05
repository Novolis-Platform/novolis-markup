namespace Novolis.Markup.Mermaid;

internal sealed class MermaidGanttParseContext
{
    internal string Title = "Gantt";
    internal Gantt Chart;
    internal GanttSection? Section;

    internal MermaidGanttParseContext() => Chart = new Gantt(Title);
}