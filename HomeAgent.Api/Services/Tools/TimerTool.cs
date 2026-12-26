using System.Text.RegularExpressions;
using System.Threading;

namespace HomeAgent.Api.Services.Tools;

public class TimerTool : ITool
{


    public string Name => "timer";

    public string Description => "Sets a timer for a specified number of minutes or seconds.";

    private static Timer? _timer;
    private static DateTime? _expiresAt;

    public Task<string> ExecuteAsync(string input)
    {
        Console.WriteLine("***** TIMER TOOL V2 *****");
        if (input.Equals("cancel", StringComparison.OrdinalIgnoreCase))
        {
            _timer?.Dispose();
            _timer = null;
            _expiresAt = null;

            return Task.FromResult("Timer cancelled.");
        }

        if (!TryParseDuration(input, out var duration))
        {
            return Task.FromResult("Please specify a valid duration, such as '20 minutes' or '30 seconds'.");

        }

        if (input.Equals("status", StringComparison.OrdinalIgnoreCase))
        {
            if (_expiresAt == null)
                return Task.FromResult("No timer is active.");

            var remaining = _expiresAt.Value - DateTime.Now;

            return Task.FromResult(
                $"Timer has {remaining:mm\\:ss} remaining.");
        }

        _timer?.Dispose();

        _expiresAt = DateTime.Now.Add(duration);

        _timer = new Timer(_ =>
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine();
            Console.WriteLine($"⏰ TIMER EXPIRED ({duration})");
            Console.ResetColor();

            _timer?.Dispose();
            _timer = null;
            _expiresAt = null;

        },
        null,
        duration,
        Timeout.InfiniteTimeSpan);


        return Task.FromResult($"Timer set for {duration.TotalMinutes:F0} minute(s).");
    }

    private static bool TryParseDuration(
    string input,
    out TimeSpan duration)
    {
        duration = TimeSpan.Zero;

        input = input.Trim().ToLower();

        // HH:MM:SS
        if (TimeSpan.TryParse(input, out duration))
        {
            return true;
        }

        var match = Regex.Match(input, @"^(\d+)([hms])$");

        if (!match.Success)
            return false;

        var value = int.Parse(match.Groups[1].Value);
        var unit = match.Groups[2].Value;

        duration = unit switch
        {
            "h" => TimeSpan.FromHours(value),
            "m" => TimeSpan.FromMinutes(value),
            "s" => TimeSpan.FromSeconds(value),
            _ => TimeSpan.Zero
        };

        return duration > TimeSpan.Zero;
    }
}