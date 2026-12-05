using FamilyTree.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace FamilyTree.Infrastructure.Services;

public sealed class RedisFamilyCacheService : IFamilyCacheService
{
    private static readonly DistributedCacheEntryOptions TreeOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
        SlidingExpiration = TimeSpan.FromMinutes(2)
    };

    private readonly IDistributedCache _cache;

    public RedisFamilyCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<string?> GetTreeAsync(Guid familyId, Guid? rootPersonId = null, string direction = "both", int depth = 0, CancellationToken cancellationToken = default, string? cacheScope = null)
    {
        try
        {
            var version = await GetVersionAsync(familyId, cancellationToken);
            return await _cache.GetStringAsync(TreeKey(familyId, rootPersonId, direction, depth, version, cacheScope), cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task SetTreeAsync(Guid familyId, string value, Guid? rootPersonId = null, string direction = "both", int depth = 0, CancellationToken cancellationToken = default, string? cacheScope = null)
    {
        try
        {
            var version = await GetVersionAsync(familyId, cancellationToken);
            await _cache.SetStringAsync(TreeKey(familyId, rootPersonId, direction, depth, version, cacheScope), value, TreeOptions, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }

    public async Task InvalidateFamilyAsync(Guid familyId, CancellationToken cancellationToken = default)
    {
        try
        {
            var version = await GetVersionAsync(familyId, cancellationToken);
            await _cache.SetStringAsync(VersionKey(familyId), (long.Parse(version) + 1).ToString(), TreeOptions, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task<string> GetVersionAsync(Guid familyId, CancellationToken cancellationToken) =>
        await _cache.GetStringAsync(VersionKey(familyId), cancellationToken) ?? "0";

    private static string VersionKey(Guid familyId) => $"family:{familyId}:tree:version";

    private static string TreeKey(Guid familyId, Guid? rootPersonId, string direction, int depth, string version, string? cacheScope) =>
        $"family:{familyId}:tree:{cacheScope ?? "shared"}:{rootPersonId?.ToString() ?? "all"}:{depth}:{direction}:v{version}";
}
