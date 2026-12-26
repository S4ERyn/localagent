namespace HomeAgent.Api.Services.Tools;

public sealed class WeatherTool : ITool
{
    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;

    public WeatherTool(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _configuration = configuration;
    }

    public string Name => "weather";

    public string Description => "Gets current weather conditions.";

    public async Task<string> ExecuteAsync(string input)
    {
        var endpoint = _configuration["Weather:Endpoint"]
            ?? throw new InvalidOperationException("Weather:Endpoint is not configured.");
        var userAgent = _configuration["Weather:UserAgent"]
            ?? throw new InvalidOperationException("Weather:UserAgent is not configured.");
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(endpoint, UriKind.Absolute));
        request.Headers.UserAgent.ParseAdd(userAgent);

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}
