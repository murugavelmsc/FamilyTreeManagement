using Asp.Versioning;
using FamilyTree.Application.Authorization;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize(Policy = "AdminOnly")]
public class AdministrationController : ControllerBase
{
    private readonly FamilyTreeDbContext _context;

    public AdministrationController(FamilyTreeDbContext context)
    {
        _context = context;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _context.Users
            .AsNoTracking()
            .Select(user => new
            {
                user.Id,
                user.Email,
                user.FirstName,
                user.LastName,
                user.IsActive,
                Roles = user.UserRoles.Select(userRole => userRole.Role!.Name).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPatch("users/{id:guid}/active")]
    public async Task<IActionResult> SetUserActive(Guid id, [FromBody] bool isActive, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user == null) return NotFound();

        user.IsActive = isActive;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedDate = DateTime.UtcNow;
        RevokeSessions(user.Id);
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(new { user.Id, user.IsActive });
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await _context.Roles
            .AsNoTracking()
            .Select(role => new { role.Id, role.Name, role.Description })
            .ToListAsync(cancellationToken);
        return Ok(roles);
    }

    [HttpPost("users/{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> AssignRole(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        var userExists = await _context.Users.AnyAsync(user => user.Id == userId, cancellationToken);
        var roleExists = await _context.Roles.AnyAsync(role => role.Id == roleId, cancellationToken);
        if (!userExists || !roleExists) return NotFound();

        var alreadyAssigned = await _context.UserRoles.AnyAsync(
            userRole => userRole.UserId == userId && userRole.RoleId == roleId,
            cancellationToken);
        if (!alreadyAssigned)
        {
            _context.UserRoles.Add(new FamilyTree.Domain.Entities.UserRole
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                RoleId = roleId,
                CreatedDate = DateTime.UtcNow
            });
            await RevokeUserSessions(userId, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Ok();
    }

    [HttpDelete("users/{userId:guid}/roles/{roleId:guid}")]
    public async Task<IActionResult> RemoveRole(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        var assignment = await _context.UserRoles.FirstOrDefaultAsync(
            userRole => userRole.UserId == userId && userRole.RoleId == roleId,
            cancellationToken);
        if (assignment == null) return NotFound();

        _context.UserRoles.Remove(assignment);
        await RevokeUserSessions(userId, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("relationship-types")]
    public async Task<IActionResult> GetRelationshipTypes(CancellationToken cancellationToken)
    {
        var types = await _context.RelationshipTypes
            .AsNoTracking()
            .OrderBy(type => type.Name)
            .Select(type => new
            {
                type.RelationshipTypeId,
                type.Name,
                type.Description,
                type.IsDirectional
            })
            .ToListAsync(cancellationToken);
        return Ok(types);
    }

    [HttpPost("relationship-types")]
    public async Task<IActionResult> CreateRelationshipType([FromBody] RelationshipTypeRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest("Name is required.");

        var nextId = await _context.RelationshipTypes.AnyAsync(cancellationToken)
            ? await _context.RelationshipTypes.MaxAsync(type => type.RelationshipTypeId, cancellationToken) + 1
            : 1;

        var type = new RelationshipTypeDefinition
        {
            RelationshipTypeId = nextId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            IsDirectional = request.IsDirectional
        };
        _context.RelationshipTypes.Add(type);
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(type);
    }

    [HttpGet("event-types")]
    public IActionResult GetEventTypes()
    {
        return Ok(Enum.GetValues<EventType>()
            .Select(type => new { id = (int)type, name = type.ToString() }));
    }

    [HttpGet("permissions")]
    public IActionResult GetPermissions()
    {
        return Ok(Application.Authorization.PermissionCatalog.All);
    }

    private void RevokeSessions(Guid userId)
    {
        var now = DateTime.UtcNow;
        foreach (var token in _context.RefreshTokens.IgnoreQueryFilters()
                     .Where(item => item.UserId == userId && !item.RevokedAt.HasValue))
        {
            token.RevokedAt = now;
            token.UpdatedDate = now;
        }
    }

    private async Task RevokeUserSessions(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstAsync(item => item.Id == userId, cancellationToken);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedDate = DateTime.UtcNow;
        RevokeSessions(userId);
    }
}

public class RelationshipTypeRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDirectional { get; set; } = true;
}
