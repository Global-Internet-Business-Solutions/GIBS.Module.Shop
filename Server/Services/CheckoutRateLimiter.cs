using System;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace GIBS.Module.Shop.Services
{
    public sealed class CheckoutRateLimiter : IDisposable
    {
        private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.CreateChained(
            PartitionedRateLimiter.Create<string, string>(ip => RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
            })),
            PartitionedRateLimiter.Create<string, string>(_ => RateLimitPartition.GetFixedWindowLimiter("global", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
            })),
            PartitionedRateLimiter.Create<string, string>(_ => RateLimitPartition.GetConcurrencyLimiter("global", _ => new ConcurrencyLimiterOptions
            {
                PermitLimit = 10, QueueLimit = 0
            })));

        public RateLimitLease Acquire(HttpContext context) => _limiter.AttemptAcquire(context.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "unknown");
        public void Dispose() => _limiter.Dispose();
    }
}
