using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AgentPlayground.Llm;

/// <summary>
/// LLM client for any OpenAI-compatible chat-completions endpoint.
/// Configuration comes from environment variables only:
///   LLM_API_KEY   (required — its presence enables this client)
///   LLM_BASE_URL  (default https://api.openai.com/v1)
///   LLM_MODEL     (default gpt-4o-mini)
/// Never hardcode keys in source.
/// </summary>
public class OpenAiCompatibleClient : ILlmClient
{
    private readonly HttpClient _http;
    private readonly string _model;

    public OpenAiCompatibleClient(HttpClient http)
    {
        _http = http;

        var apiKey = Environment.GetEnvironmentVariable("LLM_API_KEY")
            ?? throw new InvalidOperationException("LLM_API_KEY environment variable is not set.");
        var baseUrl = Environment.GetEnvironmentVariable("LLM_BASE_URL") ?? "https://api.openai.com/v1";
        _model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "gpt-4o-mini";

        _http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LLM_API_KEY"));

    public async Task<LlmResponse> CompleteAsync(
        IReadOnlyList<ChatMessage> conversation,
        IReadOnlyList<string> availableTools,
        CancellationToken ct = default)
    {
        var systemPrompt =
            "You are a ReAct-style agent. Available tools:\n" +
            string.Join("\n", availableTools.Select(t => "- " + t)) +
            "\nReply with ONE JSON object only, in one of these shapes:\n" +
            "{\"thought\":\"...\",\"tool\":\"tool-name\",\"argument\":\"...\"}\n" +
            "{\"thought\":\"...\",\"final\":\"your final answer\"}";

        var messages = new List<object> { new { role = "system", content = systemPrompt } };
        messages.AddRange(conversation.Select(m => (object)new { role = m.Role, content = m.Content }));

        var payload = JsonSerializer.Serialize(new
        {
            model = _model,
            messages,
            temperature = 0.2
        });

        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var httpResponse = await _http.PostAsync("chat/completions", content, ct);
        httpResponse.EnsureSuccessStatusCode();

        var json = await httpResponse.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var text = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        return ParseAgentReply(text);
    }

    private static LlmResponse ParseAgentReply(string text)
    {
        var trimmed = text.Trim();
        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');

        if (start >= 0 && end > start)
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed[start..(end + 1)]);
                var root = doc.RootElement;
                var thought = root.TryGetProperty("thought", out var t) ? t.GetString() ?? "" : "";

                if (root.TryGetProperty("final", out var final))
                    return new LlmResponse(thought, null, final.GetString());

                if (root.TryGetProperty("tool", out var tool))
                {
                    var argument = root.TryGetProperty("argument", out var a) ? a.GetString() ?? "" : "";
                    return new LlmResponse(thought, new ToolCall(tool.GetString() ?? "", argument), null);
                }
            }
            catch (JsonException)
            {
                // Fall through: treat the raw text as the final answer.
            }
        }

        return new LlmResponse("Model replied without a tool call.", null, trimmed);
    }
}
