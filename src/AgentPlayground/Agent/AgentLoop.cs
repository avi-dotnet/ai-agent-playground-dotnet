using AgentPlayground.Llm;

namespace AgentPlayground.Agent;

/// <summary>
/// A ReAct-style agent loop: observe → think → act, repeated until the LLM
/// produces a final answer or the step limit is reached. The step limit is
/// the safety rail — an agent must always terminate.
/// </summary>
public class AgentLoop
{
    private readonly ILlmClient _llm;
    private readonly ToolRegistry _tools;
    private readonly int _maxSteps;

    public AgentLoop(ILlmClient llm, ToolRegistry tools, int maxSteps = 8)
    {
        _llm = llm;
        _tools = tools;
        _maxSteps = maxSteps;
    }

    public async Task<string> RunAsync(string goal, CancellationToken ct = default)
    {
        var conversation = new List<ChatMessage>
        {
            new("system",
                "You are a helpful agent. Think step by step, call tools when you need " +
                "facts or computation, and answer when you have enough information."),
            new("user", goal)
        };

        for (var step = 1; step <= _maxSteps; step++)
        {
            Console.WriteLine($"--- Step {step}/{_maxSteps} ---");

            var response = await _llm.CompleteAsync(conversation, _tools.DescribeTools(), ct);
            Console.WriteLine($"Thought: {response.Thought}");

            if (response.IsFinal)
            {
                Console.WriteLine($"Final answer: {response.FinalAnswer}");
                return response.FinalAnswer!;
            }

            if (response.ToolCall is null)
            {
                // No tool call and no final answer: treat the thought as the answer.
                Console.WriteLine("No tool call requested; returning the thought as the answer.");
                return response.Thought;
            }

            Console.WriteLine($"Action: {response.ToolCall.ToolName}({response.ToolCall.Argument})");
            var observation = await _tools.ExecuteAsync(
                response.ToolCall.ToolName, response.ToolCall.Argument, ct);
            Console.WriteLine($"Observation: {observation}");

            conversation.Add(new ChatMessage("assistant",
                $"Thought: {response.Thought}\nAction: {response.ToolCall.ToolName}({response.ToolCall.Argument})"));
            conversation.Add(new ChatMessage("user", $"Observation: {observation}"));
        }

        var fallback = $"Stopped after {_maxSteps} steps without a final answer. " +
                       "Try a narrower goal or raise the step limit.";
        Console.WriteLine(fallback);
        return fallback;
    }
}
