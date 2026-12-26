namespace RateLimiterLab.Core;

public class SlidingWindowLogLimiter : IRateLimiter
{
    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _clock;
    private readonly object _lock = new();
    private readonly Dictionary<string, Queue<DateTimeOffset>> _logs = new();

    public SlidingWindowLogLimiter(int limit, TimeSpan window, TimeProvider clock)
    {
        _limit = limit;
        _window = window;
        _clock = clock;
    }

    public bool IsAllowed(string clientId)
    {
        lock (_lock)
        {
            DateTimeOffset now = _clock.GetUtcNow();

            if (!_logs.TryGetValue(clientId, out var log))
            {
                log = new Queue<DateTimeOffset>();
                _logs[clientId] = log;
            }

            // The oldest time is at the front, so remove from there until the rest are inside the window.
            while (log.Count > 0 && log.Peek() <= now - _window)
            {
                log.Dequeue();
            }

            if (log.Count >= _limit)
            {
                return false;
            }

            log.Enqueue(now);
            return true;
        }
    }
}
