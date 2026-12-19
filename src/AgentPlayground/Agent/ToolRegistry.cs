namespace AgentPlayground.Agent;

/// <summary>A tool the agent can call. Keep tools small and deterministic.</summary>
public interface IAgentTool
{
    string Name { get; }
    string Description { get; }
    Task<string> ExecuteAsync(string argument, CancellationToken ct = default);
}

/// <summary>
/// Registry of tools available to the agent. The LLM picks tools by name;
/// the registry dispatches them and returns the observation text.
/// </summary>
public class ToolRegistry
{
    private readonly Dictionary<string, IAgentTool> _tools = new(StringComparer.OrdinalIgnoreCase);

    public void Register(IAgentTool tool) => _tools[tool.Name] = tool;

    public IReadOnlyList<string> DescribeTools() =>
        _tools.Values.Select(t => $"{t.Name}: {t.Description}").ToList();

    public async Task<string> ExecuteAsync(string toolName, string argument, CancellationToken ct = default)
    {
        if (!_tools.TryGetValue(toolName, out var tool))
            return $"Error: unknown tool '{toolName}'. Available tools: {string.Join(", ", _tools.Keys)}.";

        try
        {
            return await tool.ExecuteAsync(argument, ct);
        }
        catch (Exception ex)
        {
            // Tool failures become observations so the agent can recover or explain.
            return $"Error from tool '{toolName}': {ex.Message}";
        }
    }
}
