using System.Diagnostics;

namespace LocalAgent.Services;

public class AgentService
{
    private readonly string _systemPrompt;

    private readonly OllamaClient _ollama;
    private readonly MemoryService _memory;
    private readonly MemoryEvaluatorService _evaluator;
    private readonly SpeechService _speech;
    private readonly ToolService _tools;

    public AgentService(
        OllamaClient ollama,
        MemoryService memory,
        SpeechService speech,
        ToolService tools,
        MemoryEvaluatorService evaluator,
        IConfiguration configuration)
    {
        _ollama = ollama;
        _memory = memory;
        _speech = speech;
        _tools = tools;
        _evaluator = evaluator;
        var prompt = configuration["Assistant:SystemPrompt"];
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new InvalidOperationException("Set Assistant:SystemPrompt in prompt.local.json.");
        }

        var name = configuration["Assistant:PronunciationName"];
        var pronunciation = configuration["Assistant:PronunciationValue"];
        _systemPrompt = prompt.Replace(
            "{LocalPronunciation}",
            !string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(pronunciation)
                ? $"- For {name}, use {pronunciation}"
                : string.Empty,
            StringComparison.Ordinal);
    }

    public async Task<string> ChatAsync(string message)
    {
        _memory.AddUserMessage(message);

        var history = _memory.BuildConversationHistory();

        Console.WriteLine($"Long-term memories: {_memory.MemoryCount()} | Conversation messages: {history.Split(Environment.NewLine).Length}");

        Console.WriteLine("=== MEMORY ===");
        Console.WriteLine(message);
        Console.WriteLine("==============");

        var memories = await _memory.FindRelevantMemoriesAsync(message, 3);

        foreach (var memory in memories)
        {
            Console.WriteLine($"Score: {memory.Score:F3} | {memory.Memory.Content}");
        }

        Console.WriteLine("==============");
        Console.WriteLine($"Retrieved {memories.Count} memories");
        Console.WriteLine("==============");

        // Join top 3 memories into a single string,
        // or return a default message if none are found.
        var memoryText = memories.Count == 0
            ? "No relevant memories found."
            : string.Join(
                Environment.NewLine,
                memories.Select(m => $"[{m.Score:F3}] {m.Memory.Content}")
            );

        var prompt = $"""
            {_systemPrompt}

            Conversation History:
            {history}

            Relevant Memories:
            {memoryText}

            assistant:
            """;

        var sw = Stopwatch.StartNew();

        var response = await _ollama.GenerateAsync(prompt);

        Console.WriteLine("RAW MODEL RESPONSE:");
        Console.WriteLine(response);

        // Execute tools only when the model requests one.
        if (response.StartsWith("TOOL:"))
        {
            Console.WriteLine("Tool request detected.");

            var parts = response.Split(':', 3);

            var toolName = parts[1];

            var toolInput =
                parts.Length > 2
                    ? parts[2]
                    : string.Empty;

            string toolResult;

            try
            {
                toolResult = await _tools.ExecuteAsync(
                    toolName,
                    toolInput
                );
            }
            catch (Exception ex)
            {
                toolResult = $"Tool execution failed: {ex.Message}";
                Console.WriteLine(ex);
            }

            Console.WriteLine($"Tool Result: {toolResult}");

            var finalPrompt = $"""
                {_systemPrompt}

                Tool Used:
                {toolName}

                Tool Result:
                {toolResult}

                Use the tool result to answer the user.

                Do not call another tool.

                assistant:
                """;

            var finalResponse = await _ollama.GenerateAsync(finalPrompt);

            _memory.AddAssistantMessage(finalResponse);

            if (finalResponse.Length < 1500)
            {
                await _speech.SpeakAsync(finalResponse);
            }

            return finalResponse;
        }

        // Normal response processing.
        Console.WriteLine("=== MODEL RESPONSE ===");
        Console.WriteLine(response);
        Console.WriteLine("======================");
        Console.WriteLine($"Characters: {response.Length}");

        _memory.AddAssistantMessage(response);

        var memoryDecision = await _evaluator.EvaluateAsync(
            message,
            response
        );

        if (!string.IsNullOrWhiteSpace(memoryDecision))
        {
            Console.WriteLine($"Storing Memory: {memoryDecision}");

            await _memory.StoreMemoryAsync(memoryDecision);
        }

        Console.WriteLine($"Qwen: {sw.ElapsedMilliseconds} ms");

        if (response.Length < 1500)
        {
            await _speech.SpeakAsync(response);
        }
        else
        {
            Console.WriteLine(
                $"Skipping speech due to response length: {response.Length} characters"
            );
        }

        Console.WriteLine($"Total: {sw.ElapsedMilliseconds} ms");

        return response;
    }
}