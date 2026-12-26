using HomeAgent.Api.Services.Tools;

namespace HomeAgent.Api.Services;

public sealed class ToolService
{
    private readonly IReadOnlyDictionary<string, ITool> _tools;

    public ToolService(IEnumerable<ITool> tools)
    {
        _tools = tools.ToDictionary(tool => tool.Name, StringComparer.OrdinalIgnoreCase);
    }

    public IEnumerable<ITool> GetTools() => _tools.Values;

    public bool TryGetTool(string name, out ITool? tool) => _tools.TryGetValue(name, out tool);
}
