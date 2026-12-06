using Asp.Versioning;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly FamilyTreeDbContext _dbContext;
    private readonly IFamilyAccessService _familyAccessService;

    public AuditLogsController(
        IMediator mediator,
        FamilyTreeDbContext dbContext,
        IFamilyAccessService familyAccessService)
    {
        _mediator = mediator;
        _dbContext = dbContext;
        _familyAccessService = familyAccessService;
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 50)
    {
        return Ok(await _mediator.Send(new GetAuditLogsByUserQuery
        {
            UserId = userId,
            PageNumber = pageNumber,
            PageSize = pageSize
        }));
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("entity/{entityName}/{entityId:guid}")]
    public async Task<IActionResult> GetByEntity(string entityName, Guid entityId)
    {
        return Ok(await _mediator.Send(new GetAuditLogsByEntityQuery
        {
            EntityName = entityName,
            EntityId = entityId
        }));
    }

    /// <summary>
    /// Returns audit records belonging to a family. Only its owner and family admins
    /// can inspect this history; platform administrators retain the platform endpoints.
    /// </summary>
    [HttpGet("family/{familyId:guid}")]
    public async Task<IActionResult> GetByFamily(
        Guid familyId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var access = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        if (access is not (FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin))
            return NotFound();

        var familyExists = await _dbContext.Families.AsNoTracking()
            .AnyAsync(family => family.Id == familyId, cancellationToken);
        if (!familyExists)
            return NotFound();

        var personIds = await _dbContext.Persons.IgnoreQueryFilters().AsNoTracking()
            .Where(person => person.FamilyId == familyId ||
                             person.BirthFamilyId == familyId ||
                             person.OriginalFamilyId == familyId ||
                             person.FamilyMemberships.Any(membership => membership.FamilyId == familyId))
            .Select(person => person.Id)
            .ToListAsync(cancellationToken);

        var relatedEntityIds = new HashSet<Guid>(personIds) { familyId };
        var marriageIds = await _dbContext.Marriages.IgnoreQueryFilters().AsNoTracking()
            .Where(marriage => marriage.FamilyId == familyId)
            .Select(marriage => marriage.Id)
            .ToListAsync(cancellationToken);
        var eventIds = await _dbContext.FamilyEvents.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.FamilyId == familyId)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var contributionIds = await _dbContext.FamilyContributions.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.FamilyId == familyId)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var mediaIds = await _dbContext.Media.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.FamilyId == familyId)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var locationIds = await _dbContext.Locations.IgnoreQueryFilters().AsNoTracking()
            .Where(item => item.FamilyId == familyId)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var documentIds = await _dbContext.Documents.IgnoreQueryFilters().AsNoTracking()
            .Where(item => personIds.Contains(item.PersonId))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var addressIds = await _dbContext.Addresses.IgnoreQueryFilters().AsNoTracking()
            .Where(item => personIds.Contains(item.PersonId))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        var relationshipIds = await _dbContext.Relationships.IgnoreQueryFilters().AsNoTracking()
            .Where(item => personIds.Contains(item.PersonId) || personIds.Contains(item.RelatedPersonId))
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        relatedEntityIds.UnionWith(marriageIds);
        relatedEntityIds.UnionWith(eventIds);
        relatedEntityIds.UnionWith(contributionIds);
        relatedEntityIds.UnionWith(mediaIds);
        relatedEntityIds.UnionWith(locationIds);
        relatedEntityIds.UnionWith(documentIds);
        relatedEntityIds.UnionWith(addressIds);
        relatedEntityIds.UnionWith(relationshipIds);

        var safePage = Math.Max(1, pageNumber);
        var safeSize = Math.Clamp(pageSize, 1, 200);
        var logs = await _dbContext.AuditLogs.AsNoTracking()
            .Where(log => !log.IsDeleted && relatedEntityIds.Contains(log.EntityId))
            .OrderByDescending(log => log.ChangeDate)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .Select(log => new AuditLogDto
            {
                Id = log.Id,
                UserId = log.UserId,
                Action = log.Action,
                EntityName = log.EntityName,
                EntityId = log.EntityId,
                OldValues = log.OldValues,
                NewValues = log.NewValues,
                ChangeDate = log.ChangeDate,
                IpAddress = log.IpAddress,
                UserAgent = log.UserAgent,
                UserEmail = log.User == null ? null : log.User.Email
            })
            .ToListAsync(cancellationToken);

        return Ok(logs);
    }
}
