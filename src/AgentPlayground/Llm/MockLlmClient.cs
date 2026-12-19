namespace AgentPlayground.Llm;

/// <summary>
/// Deterministic scripted LLM so the playground runs fully offline with no
/// API key. It walks a fixed scenario: calculate, check the date, answer.
/// Swap in <see cref="OpenAiCompatibleClient"/> for real reasoning.
/// </summary>
public class MockLlmClient : ILlmClient
{
    private int _turn;

    public Task<LlmResponse> CompleteAsync(
        IReadOnlyList<ChatMessage> conversation,
        IReadOnlyList<string> availableTools,
        CancellationToken ct = default)
    {
        _turn++;

        var response = _turn switch
        {
            1 => new LlmResponse(
                "The goal needs arithmetic. I'll use the calculator tool first.",
                new ToolCall("calculator", "128 * 46"),
                null),

            2 => new LlmResponse(
                "Calculation done. Now I need today's date, so I'll call the datetime tool.",
                new ToolCall("datetime", "now"),
                null),

            _ => new LlmResponse(
                "I have both observations, so I can answer now.",
                null,
                BuildFinalAnswer(conversation))
        };

        return Task.FromResult(response);
    }

    private static string BuildFinalAnswer(IReadOnlyList<ChatMessage> conversation)
    {
        var observations = conversation
            .Where(m => m.Content.StartsWith("Observation:"))
            .Select(m => m.Content["Observation:".Length..].Trim())
            .ToList();

        var calc = observations.ElementAtOrDefault(0) ?? "?";
        var when = observations.ElementAtOrDefault(1) ?? "today";

        return $"128 × 46 = {calc}. And right now it is {when}.";
    }
}
