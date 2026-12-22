namespace Notification.Application.Abstractions;

/// <summary>Remembers which integration events were already turned into notifications.</summary>
public interface IProcessedEventStore
{
    Task<bool> IsProcessedAsync(Guid eventId, CancellationToken cancellationToken);
    Task MarkProcessedAsync(Guid eventId, CancellationToken cancellationToken);
}
