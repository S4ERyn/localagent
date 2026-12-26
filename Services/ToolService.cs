using Microsoft.AspNetCore.Components.Endpoints;
using System.Net.Http.Json;

namespace LocalAgent.Services;

public sealed class ToolService
{
    private readonly HttpClient _httpClient;

    public ToolService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> ExecuteAsync(string name, string input)
    {
        Console.WriteLine($"TIMER INPUT: [{input}]");
        Console.WriteLine("================================");
        Console.WriteLine("TOOL SERVICE");
        Console.WriteLine($"Tool : {name}");
        Console.WriteLine($"Input: {input}");
        Console.WriteLine($"Base : {_httpClient.BaseAddress}");
        Console.WriteLine("================================");

        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            var endpoint =
                $"api/tools/{Uri.EscapeDataString(name.ToLower())}";

            Console.WriteLine($"POST {endpoint}");

            using var response =
                await _httpClient.PostAsJsonAsync(
                    endpoint,
                    new ToolRequest(input));

            Console.WriteLine(
                $"Status: {(int)response.StatusCode} {response.StatusCode}");

            var text =
                await response.Content.ReadAsStringAsync();

            Console.WriteLine("Response Body:");
            Console.WriteLine(text);

            Console.WriteLine(
                $"Elapsed: {sw.ElapsedMilliseconds} ms");

            response.EnsureSuccessStatusCode();

            var result =
                await response.Content.ReadFromJsonAsync<ToolResponse>();

            Console.WriteLine(
                $"Tool Result: {result?.Result}");

            return result?.Result
                ?? throw new InvalidOperationException(
                    "The tool API returned an empty result.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("TOOL SERVICE EXCEPTION");
            Console.WriteLine(ex);

            throw;
        }
    }


    private sealed record ToolRequest(string Input);
    private sealed record ToolResponse(string Result);
}