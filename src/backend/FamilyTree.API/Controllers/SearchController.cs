using Asp.Versioning;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class SearchController : ControllerBase
{
    private readonly IMediator _mediator;

    public SearchController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string searchTerm = "",
        [FromQuery] Guid? familyId = null,
        [FromQuery] DateTime? dateOfBirth = null,
        [FromQuery] FamilyTree.Domain.Enums.RelationshipType? relationshipType = null,
        [FromQuery] int? generation = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GlobalFamilySearchQuery
        {
            SearchTerm = searchTerm,
            FamilyId = familyId,
            DateOfBirth = dateOfBirth,
            RelationshipType = relationshipType,
            Generation = generation
        }, cancellationToken);
        return Ok(result);
    }
}
