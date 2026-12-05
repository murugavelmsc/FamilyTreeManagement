using Asp.Versioning;
using FamilyTree.Application.Queries;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.DTOs;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly IMediator _mediator;\n    private readonly FamilyTreeDbContext _dbContext;\n    private readonly IFamilyAccessService _familyAccessService;

    public AuditLogsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Authorize(Policy = "AdminOnly")]\n    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUser(Guid userId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 50)
    {
        return Ok(await _mediator.Send(new GetAuditLogsByUserQuery
        {
            UserId = userId,
            PageNumber = pageNumber,
            PageSize = pageSize
        }));
    }

    [Authorize(Policy = "AdminOnly")]\n    [HttpGet("entity/{entityName}/{entityId:guid}")]
    public async Task<IActionResult> GetByEntity(string entityName, Guid entityId)
    {
        return Ok(await _mediator.Send(new GetAuditLogsByEntityQuery
        {
            EntityName = entityName,
            EntityId = entityId
        }));
    }
}
