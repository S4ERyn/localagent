using System.Net.Http.Json;

namespace LocalAgent.Services;

public class EmbeddingService
{
    private readonly HttpClient _httpClient;

    public EmbeddingService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/embeddings",
            new
            {
                model = "nomic-embed-text",
                prompt = text
            });

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>();

        return result?.Embedding ?? Array.Empty<float>();
    }

    private class EmbeddingResponse
    {
        public float[] Embedding { get; set; } = [];
    }
}