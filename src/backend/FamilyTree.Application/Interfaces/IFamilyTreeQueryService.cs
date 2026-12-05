namespace FamilyTree.Application.Interfaces;

public interface IFamilyTreeQueryService
{
    Task<object> GetTreeAsync(Guid familyId, CancellationToken cancellationToken = default);
    Task<object> GetPersonTreeAsync(Guid personId, string direction, int generations, CancellationToken cancellationToken = default);
}
