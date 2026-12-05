using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.Interfaces;

public interface IFamilyAccessService
{
    Task<FamilyAccessLevel?> GetAccessLevelAsync(Guid familyId, Guid userId, CancellationToken cancellationToken = default);
}
