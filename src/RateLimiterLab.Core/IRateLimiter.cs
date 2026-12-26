namespace RateLimiterLab.Core;

public interface IRateLimiter
{
    // Returns true if this client's request may proceed, false if it must be rejected.
    bool IsAllowed(string clientId);
}
