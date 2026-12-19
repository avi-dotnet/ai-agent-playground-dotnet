namespace AgentPlayground.Llm;

/// <summary>A single message in the agent conversation.</summary>
public record ChatMessage(string Role, string Content);

/// <summary>A tool invocation requested by the LLM.</summary>
public record ToolCall(string ToolName, string Argument);

/// <summary>
/// What the LLM returns each turn: either a tool call to execute,
/// or a final answer that ends the loop.
/// </summary>
public record LlmResponse(string Thought, ToolCall? ToolCall, string? FinalAnswer)
{
    public bool IsFinal => FinalAnswer is not null;
}

/// <summary>
/// Abstraction over any chat LLM. Implementations: a deterministic mock for
/// offline demos, and an OpenAI-compatible HTTP client for real endpoints.
/// </summary>
public interface ILlmClient
{
    Task<LlmResponse> CompleteAsync(
        IReadOnlyList<ChatMessage> conversation,
        IReadOnlyList<string> availableTools,
        CancellationToken ct = default);
}
