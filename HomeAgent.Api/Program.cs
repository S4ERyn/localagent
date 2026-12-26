using HomeAgent.Api.Models;
using HomeAgent.Api.Services;
using HomeAgent.Api.Services.Tools;

var builder = WebApplication.CreateBuilder(args);
var configPath = Environment.GetEnvironmentVariable("LOCAL_AGENT_CONFIG");
if (configPath is null)
{
    var localPath = Path.Combine(builder.Environment.ContentRootPath, "local.config");
    configPath = File.Exists(localPath)
        ? localPath
        : Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "local.config"));
}
builder.Configuration.AddJsonFile(configPath);

builder.Services.AddHttpClient();
builder.Services.AddHttpClient<WeatherTool>();
builder.Services.AddHttpClient<LightTool>();
builder.Services.AddSingleton<ITool>(sp => sp.GetRequiredService<LightTool>());
builder.Services.AddSingleton<ToolService>();

builder.Services.AddSingleton<ITool, DateTool>();
builder.Services.AddSingleton<ITool, TimeTool>();
builder.Services.AddSingleton<ITool>(sp => sp.GetRequiredService<WeatherTool>());
builder.Services.AddSingleton<ITool, TimerTool>();

builder.WebHost.UseUrls(builder.Configuration["HomeAgent:ListenUrl"]
    ?? throw new InvalidOperationException("HomeAgent:ListenUrl is not configured."));

var app = builder.Build();

app.MapGet("/", () => "HomeAgent tools are running");

app.MapGet("/api/tools", (ToolService tools) =>
    tools.GetTools().Select(tool => new ToolDescription(tool.Name, tool.Description)));

app.MapGet("/api/lights/livingroom/on",
    async (LightTool lightTool) =>
        await lightTool.ExecuteAsync("livingroom on"));

app.MapGet("/api/lights/livingroom/off",
    async (LightTool lightTool) =>
        await lightTool.ExecuteAsync("livingroom off"));

app.MapGet("/api/lights/bedroom/on",
    async (LightTool lightTool) =>
        await lightTool.ExecuteAsync("bedroom on"));

app.MapGet("/api/lights/bedroom/off",
    async (LightTool lightTool) =>
        await lightTool.ExecuteAsync("bedroom off"));

app.MapPost("/api/tools/{name}", async (
    string name,
    ToolRequest request,
    ToolService tools) =>
{
    if (!tools.TryGetTool(name, out var tool) || tool is null)
    {
        return Results.NotFound(new { error = $"Tool '{name}' was not found." });
    }

    var result = await tool.ExecuteAsync(request.Input ?? string.Empty);
    return Results.Ok(new ToolResponse(result));
});

app.Run();

public sealed record ToolRequest(string? Input);
public sealed record ToolResponse(string Result);