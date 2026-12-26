namespace RateLimiterLab.Core;

public class FixedWindowLimiter : IRateLimiter
{
    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _clock;
    private readonly object _lock = new();
    private readonly Dictionary<string, (long WindowNumber, int Count)> _counters = new();

    public FixedWindowLimiter(int limit, TimeSpan window, TimeProvider clock)
    {
        _limit = limit;
        _window = window;
        _clock = clock;
    }

    public bool IsAllowed(string clientId)
    {
        lock (_lock)
        {
            // Integer division: every moment inside the same window gives the same number.
            long currentWindow = _clock.GetUtcNow().Ticks / _window.Ticks;

            // A new client, or a client whose counter belongs to an old window, starts at 0.
            int count = 0;
            if (_counters.TryGetValue(clientId, out var counter) && counter.WindowNumber == currentWindow)
            {
                count = counter.Count;
            }

            if (count >= _limit)
            {
                return false;
            }

            _counters[clientId] = (currentWindow, count + 1);
            return true;
        }
    }
}
