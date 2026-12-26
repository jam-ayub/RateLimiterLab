namespace RateLimiterLab.Core;

public class SlidingWindowCounterLimiter : IRateLimiter
{
    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _clock;
    private readonly object _lock = new();
    private readonly Dictionary<string, (long WindowNumber, int Previous, int Current)> _counters = new();

    public SlidingWindowCounterLimiter(int limit, TimeSpan window, TimeProvider clock)
    {
        _limit = limit;
        _window = window;
        _clock = clock;
    }

    public bool IsAllowed(string clientId)
    {
        lock (_lock)
        {
            long now = _clock.GetUtcNow().Ticks;
            long currentWindow = now / _window.Ticks;

            int previous = 0;
            int current = 0;
            if (_counters.TryGetValue(clientId, out var counter))
            {
                if (counter.WindowNumber == currentWindow)
                {
                    previous = counter.Previous;
                    current = counter.Current;
                }
                else if (counter.WindowNumber == currentWindow - 1)
                {
                    // We moved one window forward, so the old current count is now the previous count.
                    previous = counter.Current;
                }
            }

            // How much of the previous window the last full window of time still covers:
            // 1.0 at the start of the current window, falling towards 0.0 at its end.
            double elapsed = (double)(now % _window.Ticks) / _window.Ticks;
            double overlap = 1 - elapsed;
            double estimate = previous * overlap + current;

            if (estimate + 1 > _limit)
            {
                return false;
            }

            _counters[clientId] = (currentWindow, previous, current + 1);
            return true;
        }
    }
}
