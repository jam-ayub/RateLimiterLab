using RateLimiterLab.Core;

namespace RateLimiterLab.Tests;

public class FixedWindowLimiterTests
{
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly FixedWindowLimiter _limiter;

    public FixedWindowLimiterTests()
    {
        _limiter = new FixedWindowLimiter(limit: 5, window: TimeSpan.FromMinutes(1), _clock);
    }

    [Fact]
    public void Allows_requests_up_to_the_limit_then_rejects()
    {
        Assert.Equal(5, CountAllowed("alice", requests: 5));
        Assert.False(_limiter.IsAllowed("alice"));
    }

    [Fact]
    public void Allows_requests_again_in_the_next_window()
    {
        CountAllowed("alice", requests: 5);
        Assert.False(_limiter.IsAllowed("alice"));

        _clock.Advance(TimeSpan.FromMinutes(1));

        Assert.True(_limiter.IsAllowed("alice"));
    }

    [Fact]
    public void Each_client_has_its_own_limit()
    {
        CountAllowed("alice", requests: 5);

        Assert.False(_limiter.IsAllowed("alice"));
        Assert.True(_limiter.IsAllowed("bob"));
    }

    // This test passes, but it documents a weakness: the limit is 5 per minute,
    // yet 10 requests get through within one second.
    [Fact]
    public void Weakness_allows_double_the_limit_around_a_window_edge()
    {
        _clock.Advance(TimeSpan.FromSeconds(59)); // 10:00:59
        int beforeEdge = CountAllowed("alice", requests: 5);

        _clock.Advance(TimeSpan.FromSeconds(1)); // 10:01:00, a new window
        int afterEdge = CountAllowed("alice", requests: 5);

        Assert.Equal(10, beforeEdge + afterEdge);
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
