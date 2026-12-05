using FamilyTree.Domain.Enums;

namespace FamilyTree.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public NotificationType NotificationType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid? RelatedEntityId { get; set; }
    public string? RelatedEntityType { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime NotificationDate { get; set; }
    public DateOnly? OccurrenceDate { get; set; }

    // Navigation properties
    public User? User { get; set; }
}
