using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
public class LocationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public LocationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetLocationByIdQuery { Id = id });
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("person/{personId:guid}")]
    public async Task<IActionResult> GetByPerson(Guid personId)
    {
        return Ok(await _mediator.Send(new GetLocationsByPersonQuery { PersonId = personId }));
    }

    [HttpGet("family/{familyId:guid}/type/{locationType}")]
    public async Task<IActionResult> GetByType(Guid familyId, string locationType)
    {
        return Ok(await _mediator.Send(new GetLocationsByTypeQuery { FamilyId = familyId, LocationType = locationType }));
    }

    [HttpGet("family/{familyId:guid}/migration-map")]
    public async Task<IActionResult> GetMigrationMap(Guid familyId)
    {
        return Ok(await _mediator.Send(new GetFamilyMigrationMapQuery { FamilyId = familyId }));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLocationCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLocationCommand command)
    {
        command.Id = id;
        return Ok(await _mediator.Send(command));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return Ok(await _mediator.Send(new DeleteLocationCommand { Id = id }));
    }
}
