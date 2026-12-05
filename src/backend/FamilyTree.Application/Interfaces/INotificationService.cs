using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.Interfaces;

public sealed record NotificationMessage(
    Guid? UserId,
    NotificationType Type,
    string Title,
    string Body,
    Guid? RelatedEntityId = null,
    string? RelatedEntityType = null);

public interface INotificationService
{
    string Channel { get; }
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}
