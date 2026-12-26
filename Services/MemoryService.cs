using LocalAgent.Models;
using System.Text.Json;

namespace LocalAgent.Services;

public class MemoryService
{
    private const double MinimumSimilarityScore = 0.50;
    public int MemoryCount()
    {
        lock (_memoryLock)
        {
            return _memories.Count;
        }
    }

    public async Task<float[]> GenerateQueryEmbeddingAsync(string query)
    {
        return await _embeddingService.GenerateEmbeddingAsync(query);
    }

    public async Task<Memory?> FindBestMemoryAsync(string query)
    {
        var memories = GetMemories();
        if (memories.Count == 0)
        {
            return null;
        }

        var queryEmbedding = await GenerateQueryEmbeddingAsync(query);

        Memory? bestMemory = null;
        double bestScore = double.MinValue;

        foreach (var memory in memories)
        {
            var score = CosineSimilarity(queryEmbedding, memory.Embedding);

            if (score > bestScore)
            {
                bestScore = score;
                bestMemory = memory;
            }
        }
        Console.WriteLine("==============");
        Console.WriteLine($"Retrieved Memory: {bestMemory?.Content}");
        Console.WriteLine($"Best memory score: {bestScore:F3}");

        //This uses the score to determine if it should save it, it's dropping things I want saved
        if (bestScore < MinimumSimilarityScore)
        {
            Console.WriteLine($"Memory rejected. Score {bestScore:F3} below threshold {MinimumSimilarityScore:F3}");

            return null;
        }

        return bestMemory;
    }

    public async Task<List<MemoryMatch>> FindRelevantMemoriesAsync(
    string query,
    int maxResults = 3)
    {
        var memories = GetMemories();
        if (memories.Count == 0)
        {
            return [];
        }

        var queryEmbedding = await GenerateQueryEmbeddingAsync(query);

        var matches = memories
            .Select(memory =>
            {
                var score = CosineSimilarity(
                    queryEmbedding,
                    memory.Embedding);

                return new MemoryMatch(memory, score);
            })
            .Where(m => m.Score >= MinimumSimilarityScore)
            .OrderByDescending(m => m.Score)
            .Take(maxResults)
            .ToList();

        Console.WriteLine("==============");
        Console.WriteLine($"Retrieved {matches.Count} memories");

        foreach (var match in matches)
        {
            Console.WriteLine(
                $"Score: {match.Score:F3} | {match.Memory.Content}");
        }

        return matches;
    }

    private readonly List<ChatMessage> _messages = new();
    private readonly object _memoryLock = new();
    private readonly string _memoryPath;
    private List<Memory> _memories;
    private readonly EmbeddingService _embeddingService;

    private static double CosineSimilarity(
    float[] a,
    float[] b)
    {
        double dotProduct = 0;
        double magnitudeA = 0;
        double magnitudeB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            magnitudeA += a[i] * a[i];
            magnitudeB += b[i] * b[i];
        }

        return dotProduct /
               (Math.Sqrt(magnitudeA) *
                Math.Sqrt(magnitudeB));
    }

    public IReadOnlyList<Memory> GetMemories()
    {
        lock (_memoryLock)
        {
            return _memories.ToArray();
        }
    }

    public async Task StoreMemoryAsync(string content)
    {
        var embedding = await _embeddingService.GenerateEmbeddingAsync(content);

        var memory = new Memory(
            content,
            embedding,
            DateTime.UtcNow);

        StoreMemory(memory);
        Console.WriteLine($"Stored Memory: {content}");
    }

    public MemoryService(EmbeddingService embeddingService, IWebHostEnvironment environment)
    {
        _embeddingService = embeddingService;
        _memoryPath = Path.Combine(environment.ContentRootPath, "data", "memories.json");
        _memories = LoadMemories();
    }

    public void StoreMemory(Memory memory)
    {
        if (!IsValidMemory(memory))
        {
            throw new ArgumentException("A memory must have content, a timestamp, and a nonzero finite embedding.", nameof(memory));
        }

        lock (_memoryLock)
        {
            List<Memory> updated = [.. _memories, memory];
            Directory.CreateDirectory(Path.GetDirectoryName(_memoryPath)!);
            var tempPath = $"{_memoryPath}.{Guid.NewGuid():N}.tmp";
            var file = File.Open(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (file)
                {
                    JsonSerializer.Serialize(file, updated);
                    file.Flush(flushToDisk: true);
                }

                File.Move(tempPath, _memoryPath, overwrite: true);
            }
            finally
            {
                File.Delete(tempPath);
            }

            _memories = updated;
        }
    }

    private List<Memory> LoadMemories()
    {
        try
        {
            using var file = File.OpenRead(_memoryPath);
            var memories = JsonSerializer.Deserialize<List<Memory>>(file);
            if (memories is null || memories.Any(memory => !IsValidMemory(memory)))
            {
                throw new InvalidDataException($"Invalid memory data in '{_memoryPath}'.");
            }

            return memories;
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (DirectoryNotFoundException)
        {
            return [];
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid JSON in '{_memoryPath}'.", ex);
        }
    }

    private static bool IsValidMemory(Memory? memory) =>
        memory is not null &&
        !string.IsNullOrWhiteSpace(memory.Content) &&
        memory.CreatedAt != default &&
        memory.Embedding is { Length: > 0 } embedding &&
        embedding.All(float.IsFinite) &&
        embedding.Any(value => value != 0);

    public void AddUserMessage(string content)
    {
        _messages.Add(
            new ChatMessage(
                "user",
                content));
    }

    public void AddAssistantMessage(string content)
    {
        _messages.Add(
            new ChatMessage(
                "assistant",
                content));
    }

    public string BuildConversationHistory()
    {
        return string.Join(
            Environment.NewLine,
            _messages.Select(m =>
                $"{m.Role}: {m.Content}"));
    }


}