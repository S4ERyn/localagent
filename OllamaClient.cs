using System.Net.Http.Json;
using System.Text.Json;

namespace LocalAgent.Services;

public class OllamaClient
{
    private readonly HttpClient _http;

    public OllamaClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<string> GenerateAsync(string prompt)
    {
        var request = new
        {
            model = "qwen2.5:3b",
            stream = false,
            prompt = prompt
        };

        var response = await _http.PostAsJsonAsync(
            "api/generate",
            request);

        response.EnsureSuccessStatusCode();

        var json =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        return json.GetProperty("response").GetString()!;
    }
}