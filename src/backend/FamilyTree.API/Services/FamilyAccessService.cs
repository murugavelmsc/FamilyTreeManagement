using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.API.Services;

public sealed class FamilyAccessService : IFamilyAccessService
{
    private readonly FamilyTreeDbContext _dbContext;

    public FamilyAccessService(FamilyTreeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FamilyAccessLevel?> GetAccessLevelAsync(Guid familyId, Guid userId, CancellationToken cancellationToken = default)
    {
        var family = await _dbContext.Families.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == familyId, cancellationToken);
        if (family == null)
            return null;

        if (family.OwnerId == userId)
            return FamilyAccessLevel.FamilyOwner;

        var sharing = await _dbContext.FamilySharings.AsNoTracking()
            .FirstOrDefaultAsync(item => item.FamilyId == familyId &&
                                         item.SharedWithUserId == userId &&
                                         !item.IsDeleted &&
                                         (!item.ExpiryDate.HasValue || item.ExpiryDate > DateTime.UtcNow),
                cancellationToken);

        return sharing?.AccessLevel ??
               (!family.IsPrivate ? FamilyAccessLevel.Guest : null);
    }
}
