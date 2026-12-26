namespace HomeAgent.Api.Services.Tools;

public sealed class LightTool : ITool
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public LightTool(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public string Name => "lights";

    public string Description => "Controls the living room and bedroom lights. Input: livingroom on|off or bedroom on|off.";

    public async Task<string> ExecuteAsync(string input)
    {
        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[1] switch
        {
            "on" => "1",
            "off" => "0",
            _ => string.Empty
        }, out var state))
        {
            return "Invalid input. Use 'livingroom on|off' or 'bedroom on|off'.";
        }

        var room = parts[0].ToLowerInvariant();
        if (room is not ("livingroom" or "bedroom"))
        {
            return "Invalid room. Use 'livingroom' or 'bedroom'.";
        }

        var endpoint = _configuration[$"Lights:{room}"]
            ?? throw new InvalidOperationException($"Lights:{room} is not configured.");
        return await SetLightStateAsync(new Uri(endpoint, UriKind.Absolute), state);
    }

    private async Task<string> SetLightStateAsync(Uri endpoint, int state)
    {
        var xml =
            $"""
            <?xml version="1.0"?>
            <s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
                <s:Body>
                    <u:SetBinaryState xmlns:u="urn:Belkin:service:basicevent:1">
                        <BinaryState>{state}</BinaryState>
                    </u:SetBinaryState>
                </s:Body>
            </s:Envelope>
            """;

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);
        request.Headers.Add("SOAPACTION", "\"urn:Belkin:service:basicevent:1#SetBinaryState\"");
        request.Content = new StringContent(xml, System.Text.Encoding.UTF8, "text/xml");

        using var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode
            ? "Success"
            : $"Failed: {response.StatusCode}";
    }
}
