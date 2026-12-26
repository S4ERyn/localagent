namespace LocalAgent.Services;

public class MemoryEvaluatorService
{
    private readonly OllamaClient _ollama;

    public MemoryEvaluatorService(
        OllamaClient ollama)
    {
        _ollama = ollama;
    }

    public async Task<string?> EvaluateAsync(
        string userMessage,
        string assistantResponse)
    {
        var prompt = $"""
Analyze the user's statement to determine if the statement should be stored as a long-term memory.

User statement:
{userMessage}

You are an internal computer tasked with classifying user text sent via terminal. You only evaluate the stement itself, you are not answering the statement.
Classify the statement as worthy of retaining or not. A worthy memory is an important detail an assistant might want to retain to provide better service to their client.  If the user asks to remember something, says don't forget, keep in mind, or something similar, always store.
When sending a memory, summarize the gist of the statement, it shouldn't be word for word.

Return:
MEMORY: <summary>

Otherwise return:

NO_MEMORY
""";

        Console.WriteLine("=== MEMORY PROMPT ===");
        Console.WriteLine(userMessage);
        Console.WriteLine("=====================");

        var result = await _ollama.GenerateAsync(prompt);

        Console.WriteLine("=== MEMORY RESULT ===");
        Console.WriteLine(result);
        Console.WriteLine("=====================");

        if (result.StartsWith("MEMORY:"))
        {
            result = result.Trim(); //+ " | " + userMessage.Trim();
            Console.WriteLine("Memory stored as: " + result);
            return result["MEMORY:".Length..];
        }

        return null;
    }
}