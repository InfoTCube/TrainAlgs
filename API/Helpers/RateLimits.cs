using System.Threading.RateLimiting;
using API.Extensions;

namespace API.Helpers;

/// <summary>Whoever goes over a limit gets a 429 answer.</summary>
public static class RateLimits
{
    /// <summary>Submissions of one user to all tasks together: 5 at once, then one every 6 seconds.</summary>
    public const string Submissions = "submissions";
    /// <summary>Friend requests and duels of one user: 20 at once, then one every 6 seconds.</summary>
    public const string Invitations = "invitations";
    /// <summary>Requests that send an email, from one address on the network: 5 in 15 minutes.</summary>
    public const string Emails = "emails";

    public static RateLimitPartition<string> ForSubmissions(HttpContext context) => ByUser(context, 5);

    public static RateLimitPartition<string> ForInvitations(HttpContext context) => ByUser(context, 20);

    private static RateLimitPartition<string> ByUser(HttpContext context, int atOnce) =>
        RateLimitPartition.GetTokenBucketLimiter(context.User.GetUsername() ?? "", _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = atOnce, TokensPerPeriod = 1, ReplenishmentPeriod = TimeSpan.FromSeconds(6), QueueLimit = 0
        });

    // ponytail: behind a reverse proxy everybody shares one address, add UseForwardedHeaders when there is one
    public static RateLimitPartition<string> ForEmails(HttpContext context) =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5, Window = TimeSpan.FromMinutes(15), QueueLimit = 0
        });
}
