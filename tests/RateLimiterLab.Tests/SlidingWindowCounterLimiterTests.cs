using RateLimiterLab.Core;

namespace RateLimiterLab.Tests;

public class SlidingWindowCounterLimiterTests
{
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly SlidingWindowCounterLimiter _limiter;

    public SlidingWindowCounterLimiterTests()
    {
        _limiter = new SlidingWindowCounterLimiter(limit: 5, window: TimeSpan.FromMinutes(1), _clock);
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
    public void Forgets_requests_older_than_the_previous_window()
    {
        CountAllowed("alice", requests: 5);

        _clock.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal(5, CountAllowed("alice", requests: 5));
    }

    // This test passes, but it documents a weakness: the count is only an estimate.
    // All 5 earlier requests are 31 seconds old, so an exact limiter would allow 0 here.
    // This one assumes they were spread evenly, estimates 5 * 0.5 = 2.5, and allows 2 more.
    [Fact]
    public void Weakness_estimate_can_allow_slightly_more_than_the_limit()
    {
        _clock.Advance(TimeSpan.FromSeconds(59)); // 10:00:59
        CountAllowed("alice", requests: 5);

        _clock.Advance(TimeSpan.FromSeconds(31)); // 10:01:30, halfway through the window

        Assert.Equal(2, CountAllowed("alice", requests: 5));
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
