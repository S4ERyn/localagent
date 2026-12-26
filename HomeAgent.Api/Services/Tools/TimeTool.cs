namespace HomeAgent.Api.Services.Tools;

public sealed class TimeTool : ITool
{
    public string Name => "time";

    public string Description => "Gets the current local system time.";

    public Task<string> ExecuteAsync(string input)
    {
        return Task.FromResult(DateTime.Now.ToString("F"));
    }
}
