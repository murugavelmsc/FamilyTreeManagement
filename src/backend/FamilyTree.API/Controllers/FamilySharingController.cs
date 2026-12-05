using Asp.Versioning;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class FamilySharingController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IFamilyAccessService? _familyAccessService;
    private readonly ICurrentUserService? _currentUserService;

    public FamilySharingController(
        IMediator mediator,
        IFamilyAccessService? familyAccessService = null,
        ICurrentUserService? currentUserService = null)
    {
        _mediator = mediator;
        _familyAccessService = familyAccessService;
        _currentUserService = currentUserService;
    }

    [HttpGet("family/{familyId:guid}")]
    public async Task<IActionResult> GetByFamily(Guid familyId)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return NotFound();

        var accessLevel = await GetAccessLevel(familyId, currentUserId);
        if (!accessLevel.HasValue)
            return NotFound();
        if (!CanManageSharing(accessLevel.Value))
            return Forbid();

        return Ok(await _mediator.Send(new GetFamilySharingsByFamilyQuery { FamilyId = familyId }));
    }

    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId)
    {
        if (!TryGetCurrentUserId(out var currentUserId) || userId != currentUserId)
            return NotFound();

        return Ok(await _mediator.Send(new GetFamiliesSharededWithUserQuery { UserId = userId }));
    }

    [HttpGet("family/{familyId:guid}/user/{userId:guid}/access")]
    public async Task<IActionResult> CheckAccess(Guid familyId, Guid userId)
    {
        if (!TryGetCurrentUserId(out var currentUserId) || userId != currentUserId)
            return NotFound();

        var result = await _mediator.Send(new CheckFamilyAccessQuery { FamilyId = familyId, UserId = userId });
        return result.HasValue ? Ok(result.Value) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Share([FromBody] ShareFamilyCommand command)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return NotFound();

        var accessLevel = await GetAccessLevel(command.FamilyId, currentUserId);
        if (!accessLevel.HasValue)
            return NotFound();
        if (!CanManageSharing(accessLevel.Value))
            return Forbid();
        if (command.SharedWithUserId == currentUserId)
            return BadRequest(new { message = "You cannot change your own family access." });
        if (command.AccessLevel == FamilyAccessLevel.FamilyOwner)
            return BadRequest(new { message = "Use the family ownership transfer operation to assign an owner." });
        if (accessLevel == FamilyAccessLevel.FamilyAdmin &&
            command.AccessLevel is FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin)
            return Forbid();

        return Ok(await _mediator.Send(command));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFamilySharingCommand command)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return NotFound();

        var sharing = await _mediator.Send(new GetFamilySharingByIdQuery { Id = id });
        if (sharing == null)
            return NotFound();
        var accessLevel = await GetAccessLevel(sharing.FamilyId, currentUserId);
        if (!accessLevel.HasValue)
            return NotFound();
        if (!CanManageSharing(accessLevel.Value))
            return Forbid();
        if (sharing.SharedWithUserId == currentUserId)
            return BadRequest(new { message = "You cannot change your own family access." });
        if (sharing.AccessLevel == FamilyAccessLevel.FamilyOwner ||
            command.AccessLevel == FamilyAccessLevel.FamilyOwner)
            return BadRequest(new { message = "Transfer ownership before changing the family owner." });
        if (accessLevel == FamilyAccessLevel.FamilyAdmin &&
            (sharing.AccessLevel is FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin ||
             command.AccessLevel is FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin))
            return Forbid();

        command.Id = id;
        return Ok(await _mediator.Send(command));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid id)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
            return NotFound();

        var sharing = await _mediator.Send(new GetFamilySharingByIdQuery { Id = id });
        if (sharing == null)
            return NotFound();
        var accessLevel = await GetAccessLevel(sharing.FamilyId, currentUserId);
        if (!accessLevel.HasValue)
            return NotFound();
        if (!CanManageSharing(accessLevel.Value))
            return Forbid();
        if (sharing.AccessLevel == FamilyAccessLevel.FamilyOwner)
            return BadRequest(new { message = "Transfer ownership before removing the family owner." });
        if (sharing.SharedWithUserId == currentUserId ||
            (accessLevel == FamilyAccessLevel.FamilyAdmin &&
             sharing.AccessLevel is FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin))
            return Forbid();

        return Ok(await _mediator.Send(new RemoveFamilySharingCommand { Id = id }));
    }

    private bool TryGetCurrentUserId(out Guid userId) =>
        Guid.TryParse(_currentUserService?.UserId, out userId);

    private Task<FamilyAccessLevel?> GetAccessLevel(Guid familyId, Guid userId) =>
        User.IsInRole("Admin")
            ? Task.FromResult<FamilyAccessLevel?>(FamilyAccessLevel.FamilyOwner)
            : _familyAccessService?.GetAccessLevelAsync(familyId, userId)
              ?? Task.FromResult<FamilyAccessLevel?>(null);

    private static bool CanManageSharing(FamilyAccessLevel accessLevel) =>
        accessLevel is FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin;
}
