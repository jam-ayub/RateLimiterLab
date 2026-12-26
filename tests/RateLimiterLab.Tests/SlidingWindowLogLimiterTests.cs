using RateLimiterLab.Core;

namespace RateLimiterLab.Tests;

public class SlidingWindowLogLimiterTests
{
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly SlidingWindowLogLimiter _limiter;

    public SlidingWindowLogLimiterTests()
    {
        _limiter = new SlidingWindowLogLimiter(limit: 5, window: TimeSpan.FromMinutes(1), _clock);
    }

    [Fact]
    public void Allows_requests_up_to_the_limit_then_rejects()
    {
        Assert.Equal(5, CountAllowed("alice", requests: 5));
        Assert.False(_limiter.IsAllowed("alice"));
    }

    [Fact]
    public void Each_client_has_its_own_limit()
    {
        CountAllowed("alice", requests: 5);

        Assert.False(_limiter.IsAllowed("alice"));
        Assert.True(_limiter.IsAllowed("bob"));
    }

    // Same scenario as the fixed window weakness test: there 10 got through, here only 5.
    [Fact]
    public void Does_not_allow_a_burst_around_a_window_edge()
    {
        _clock.Advance(TimeSpan.FromSeconds(59)); // 10:00:59
        int beforeEdge = CountAllowed("alice", requests: 5);

        _clock.Advance(TimeSpan.FromSeconds(1)); // 10:01:00
        int afterEdge = CountAllowed("alice", requests: 5);

        Assert.Equal(5, beforeEdge);
        Assert.Equal(0, afterEdge);
    }

    [Fact]
    public void Frees_a_slot_only_when_an_old_request_leaves_the_window()
    {
        CountAllowed("alice", requests: 1); // 10:00:00
        _clock.Advance(TimeSpan.FromSeconds(30));
        CountAllowed("alice", requests: 4); // 10:00:30

        _clock.Advance(TimeSpan.FromSeconds(29)); // 10:00:59, all 5 are still inside the window
        Assert.False(_limiter.IsAllowed("alice"));

        _clock.Advance(TimeSpan.FromSeconds(1)); // 10:01:00, only the first request has left
        Assert.Equal(1, CountAllowed("alice", requests: 5));
    }

    private int CountAllowed(string clientId, int requests)
    {
        int allowed = 0;
        for (int i = 0; i < requests; i++)
        {
            if (_limiter.IsAllowed(clientId))
            {
                allowed++;
            }
        }
        return allowed;
    }
}
