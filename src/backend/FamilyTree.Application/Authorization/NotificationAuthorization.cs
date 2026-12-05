using FamilyTree.Application.Interfaces;

namespace FamilyTree.Application.Authorization;

public static class NotificationAuthorization
{
    public static void EnsureOwner(ICurrentUserService? currentUserService, Guid ownerId)
    {
        if (currentUserService == null ||
            (Guid.TryParse(currentUserService.UserId, out var currentUserId) && currentUserId == ownerId))
            return;

        throw new KeyNotFoundException("Notification not found.");
    }
}
