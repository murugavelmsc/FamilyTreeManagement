namespace FamilyTree.Application.Interfaces;

public sealed record FamilyRealtimeEvent(
    Guid FamilyId,
    string EventName,
    Guid? EntityId,
    object? Data = null);

public interface IFamilyRealtimeService
{
    Task PublishAsync(FamilyRealtimeEvent realtimeEvent, CancellationToken cancellationToken = default);
}
