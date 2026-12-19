# AI Agent Playground (.NET)

A small, honest learning project: a **ReAct-style AI agent loop in C#** that observes, thinks, acts with tools, and iterates until it can answer — with a deterministic mock LLM so it runs fully offline, and a pluggable OpenAI-compatible client for real models.

Built by [Abhishek Rana (Avi)](https://github.com/avi-dotnet), Senior .NET Full-Stack Developer, while building AI-agent skills on top of 7+ years of .NET experience. This is a playground for learning agent patterns, not a production framework.

## What It Demonstrates

- **The agent loop** — observe → think → act → observe, with a hard step limit so the agent always terminates
- **Tool calling** — the model picks tools by name; a registry dispatches them and returns observations
- **A clean LLM abstraction** — swap the mock client for any OpenAI-compatible endpoint without touching agent code
- **Offline-first demo** — `MockLlmClient` returns scripted, deterministic responses so anyone can run it with no API key

## How the Loop Works

```mermaid
flowchart TD
    Goal[User goal] --> Think[LLM thinks:<br/>pick a tool or answer]
    Think -->|tool call| Act[ToolRegistry executes tool]
    Act --> Observe[Observation fed back to LLM]
    Observe --> Think
    Think -->|final answer| Done[Answer returned]
    Think -.->|step limit reached| Stop[Stop safely]
```

Each iteration, the agent sends the conversation (goal + prior thoughts, actions and observations) to the LLM. The LLM either requests a tool call or produces a final answer. Tool results are appended as observations and the loop repeats, up to `MaxSteps`.

## Run It

### Offline demo (no API key needed)

```bash
git clone https://github.com/avi-dotnet/ai-agent-playground-dotnet.git
cd ai-agent-playground-dotnet
dotnet run --project src/AgentPlayground
```

The mock LLM walks through a scripted scenario: it calculates an expression with the calculator tool, checks the current date/time, then composes a final answer — printing every thought, action and observation so you can watch the loop work.

### With a real LLM

Set environment variables for any OpenAI-compatible chat-completions endpoint:

```bash
export LLM_API_KEY="your-key"
export LLM_BASE_URL="https://api.openai.com/v1"   # default
export LLM_MODEL="gpt-4o-mini"                    # default
dotnet run --project src/AgentPlayground -- "What is 128 * 46, and what day is it today?"
```

When `LLM_API_KEY` is set, the app uses `OpenAiCompatibleClient`; otherwise it falls back to the mock. Keys are read from the environment only — never hardcode them.

## Project Layout

| File | Purpose |
|---|---|
| `Agent/AgentLoop.cs` | The observe-think-act loop with step limit |
| `Agent/ToolRegistry.cs` | Registers tools by name and dispatches calls |
| `Tools/CalculatorTool.cs` | Safe arithmetic evaluation tool |
| `Tools/DateTimeTool.cs` | Current date/time tool |
| `Llm/ILlmClient.cs` | LLM abstraction + message/tool-call records |
| `Llm/MockLlmClient.cs` | Deterministic scripted LLM for offline runs |
| `Llm/OpenAiCompatibleClient.cs` | HttpClient-based client for real endpoints |

## Adding a Tool

Implement `IAgentTool` (name, description, `ExecuteAsync`), register it in `Program.cs`, and the agent can call it. Keep tools small, deterministic and side-effect-aware — the LLM decides *when* to call them, your code decides *what* they can do.

## Tech Stack

C# · .NET 8 · HttpClient · System.Text.Json — zero external packages.

## License

MIT — see [LICENSE](LICENSE).
