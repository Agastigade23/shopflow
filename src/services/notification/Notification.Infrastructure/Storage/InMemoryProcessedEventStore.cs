using Microsoft.Extensions.Caching.Memory;
using Notification.Application.Abstractions;

namespace Notification.Infrastructure.Storage;

/// <summary>
/// Process-local de-duplication with a one hour memory. It is lost on restart, which is acceptable
/// for log notifications; swap in a Redis-backed implementation if the sender becomes a real provider.
/// </summary>
public sealed class InMemoryProcessedEventStore(IMemoryCache cache) : IProcessedEventStore
{
    private static readonly TimeSpan Retention = TimeSpan.FromHours(1);

    public Task<bool> IsProcessedAsync(Guid eventId, CancellationToken cancellationToken) =>
        Task.FromResult(cache.TryGetValue(Key(eventId), out _));

    public Task MarkProcessedAsync(Guid eventId, CancellationToken cancellationToken)
    {
        cache.Set(Key(eventId), true, Retention);
        return Task.CompletedTask;
    }

    private static string Key(Guid eventId) => $"processed-event:{eventId:N}";
}
