using AgentPlayground.Agent;
using AgentPlayground.Llm;
using AgentPlayground.Tools;

Console.WriteLine("=== AI Agent Playground (.NET) ===");
Console.WriteLine("A ReAct-style agent loop: observe -> think -> act.");
Console.WriteLine();

// Register the tools the agent may call.
var tools = new ToolRegistry();
tools.Register(new CalculatorTool());
tools.Register(new DateTimeTool());

// Use a real LLM when LLM_API_KEY is set; otherwise the offline mock.
ILlmClient llm;
if (OpenAiCompatibleClient.IsConfigured)
{
    llm = new OpenAiCompatibleClient(new HttpClient());
    Console.WriteLine("LLM: OpenAI-compatible endpoint (LLM_API_KEY detected).");
}
else
{
    llm = new MockLlmClient();
    Console.WriteLine("LLM: MockLlmClient (offline demo). Set LLM_API_KEY to use a real model.");
}

var goal = args.Length > 0
    ? string.Join(" ", args)
    : "What is 128 * 46, and what day is it today?";

Console.WriteLine($"Goal: {goal}");
Console.WriteLine();

var agent = new AgentLoop(llm, tools, maxSteps: 8);
var answer = await agent.RunAsync(goal);

Console.WriteLine();
Console.WriteLine($"Answer: {answer}");
