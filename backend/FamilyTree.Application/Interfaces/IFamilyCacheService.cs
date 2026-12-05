namespace FamilyTree.Application.Interfaces;

public interface IFamilyCacheService
{
    Task<string?> GetTreeAsync(Guid familyId, Guid? rootPersonId = null, string direction = "both", int depth = 0, CancellationToken cancellationToken = default, string? cacheScope = null);
    Task SetTreeAsync(Guid familyId, string value, Guid? rootPersonId = null, string direction = "both", int depth = 0, CancellationToken cancellationToken = default, string? cacheScope = null);
    Task InvalidateFamilyAsync(Guid familyId, CancellationToken cancellationToken = default);
}
