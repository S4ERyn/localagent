namespace HomeAgent.Api.Services.Tools;

public sealed class DateTool : ITool
{
    public string Name => "date";

    public string Description => "Gets the current local date.";

    public Task<string> ExecuteAsync(string input)
    {
        return Task.FromResult(DateTime.Now.ToLongDateString());
    }
}
