using System.Diagnostics;
using Microsoft.AspNetCore.WebUtilities;

namespace LocalAgent.Services;

public class SpeechService
{
    private readonly HttpClient _http;
    private readonly string _endpoint;
    private readonly string _speaker;
    private readonly string _outputPath;

    public SpeechService(HttpClient http, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _http = http;
        _endpoint = configuration["Speech:Endpoint"]
            ?? throw new InvalidOperationException("Speech:Endpoint is not configured.");
        _speaker = configuration["Speech:SpeakerId"]
            ?? throw new InvalidOperationException("Speech:SpeakerId is not configured.");
        var outputPath = configuration["Speech:OutputPath"]
            ?? throw new InvalidOperationException("Speech:OutputPath is not configured.");
        _outputPath = Path.GetFullPath(outputPath, environment.ContentRootPath);
    }
    public async Task SpeakAsync(string text)
    {
        var sw = Stopwatch.StartNew();
        var url = QueryHelpers.AddQueryString(_endpoint, new Dictionary<string, string?>
        {
            ["text"] = text,
            ["speaker_id"] = _speaker
        });

        try
        {
            var audioBytes = await _http.GetByteArrayAsync(url);

            Directory.CreateDirectory(Path.GetDirectoryName(_outputPath)!);
            await File.WriteAllBytesAsync(
                _outputPath,
                audioBytes);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"TTS Error: {ex.Message}");

            return;
        }

        Console.WriteLine($"Speech Length: {text.Length}");
        Console.WriteLine($"Speech generation: {sw.ElapsedMilliseconds} ms");

        Process.Start(new ProcessStartInfo
        {
            FileName = _outputPath,
            UseShellExecute = true
        });
    }

}