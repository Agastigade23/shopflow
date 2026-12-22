namespace Notification.Domain;

/// <summary>A user-facing notification derived from exactly one integration event.</summary>
public sealed record NotificationMessage(
    Guid SourceEventId,
    NotificationKind Kind,
    Guid OrderId,
    Guid? UserId,
    string Subject,
    string Body,
    DateTimeOffset OccurredAt);
