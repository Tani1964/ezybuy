using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ezybuy.Auth;

// Slows down password guessing. Counts are kept in memory: they reset when the app
// restarts, and each server would count separately if you ran more than one.
public sealed class AuthRateLimits : IDisposable
{
    public const string PerAddressPolicy = "auth-per-address";
    public const string TooManyAttempts = "Too many attempts. Please try again later.";

    // Counted per address AND email. Counting by email alone would let anyone
    // lock a customer out just by typing wrong passwords for them.
    private readonly PartitionedRateLimiter<(string Address, string Email)> _logins =
        PartitionedRateLimiter.Create<(string Address, string Email), (string, string)>(key =>
            RateLimitPartition.GetFixedWindowLimiter<(string, string)>(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15)
            }));

    public RateLimitLease TryLogin(HttpContext context, string normalizedEmail) =>
        _logins.AttemptAcquire((AddressKey(context.Connection.RemoteIpAddress), normalizedEmail));

    public void Dispose() => _logins.Dispose();

    // Covers every request to AuthController, whichever account it is about.
    public static void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            SetRetryAfter(context.HttpContext.Response, context.Lease);
            await context.HttpContext.Response.WriteAsync(TooManyAttempts, cancellationToken);
        };
        options.AddPolicy(PerAddressPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                AddressKey(context.Connection.RemoteIpAddress),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
    }

    public static void SetRetryAfter(HttpResponse response, RateLimitLease lease)
    {
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }
    }

    private static string AddressKey(IPAddress? address)
    {
        if (address == null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        // One IPv6 customer controls a whole /64 network, so count that as one address.
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, 8)
            : address.ToString();
    }
}
