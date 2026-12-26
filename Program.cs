using LocalAgent.Services;
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile(
    Environment.GetEnvironmentVariable("LOCAL_AGENT_CONFIG") ?? "local.config");
builder.Configuration.AddJsonFile("prompt.local.json");

if (builder.Configuration["LocalAgent:LaunchProfile"] is { } profile)
{
    builder.WebHost.UseUrls(builder.Configuration[$"LocalAgent:ListenUrls:{profile}"]
        ?? throw new InvalidOperationException($"LocalAgent:ListenUrls:{profile} is not configured."));
}

builder.Services.AddHttpClient<OllamaClient>(ConfigureOllama);
builder.Services.AddSingleton<AgentService>();
builder.Services.AddSingleton<MemoryService>();
builder.Services.AddSingleton<MemoryEvaluatorService>();
builder.Services.AddHttpClient<EmbeddingService>(ConfigureOllama);
builder.Services.AddHttpClient<SpeechService>();
builder.Services.AddHttpClient<ToolService>((serviceProvider, client) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["ToolApi:BaseUrl"]
        ?? throw new InvalidOperationException("ToolApi:BaseUrl is not configured.");

    client.BaseAddress = new Uri(baseUrl);
});


var app = builder.Build();
app.Services.GetRequiredService<MemoryService>();

app.MapGet("/", () => "Agent is running");

app.MapPost(
    "/chat",
    async (
        ChatRequest request,
        AgentService agent) =>
    {
        var response =
            await agent.ChatAsync(
                request.Message);

        return Results.Ok(new
        {
            response
        });
    });
app.Run();

static void ConfigureOllama(IServiceProvider services, HttpClient client)
{
    var url = services.GetRequiredService<IConfiguration>()["Ollama:BaseUrl"]
        ?? throw new InvalidOperationException("Ollama:BaseUrl is not configured.");
    client.BaseAddress = new Uri(url, UriKind.Absolute);
}

public record ChatRequest(string Message);