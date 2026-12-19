using AgentPlayground.Agent;

namespace AgentPlayground.Tools;

/// <summary>Returns the current local date and time.</summary>
public class DateTimeTool : IAgentTool
{
    public string Name => "datetime";
    public string Description => "Get the current date and time, e.g. datetime(\"now\")";

    public Task<string> ExecuteAsync(string argument, CancellationToken ct = default)
    {
        var now = DateTimeOffset.Now;
        return Task.FromResult(
            $"{now:dddd, dd MMMM yyyy, HH:mm:ss} (UTC{now.Offset:hh\\:mm})");
    }
}
