using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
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
public class FamilyEventsController : ControllerBase
{
    private readonly IMediator _mediator;

    public FamilyEventsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FamilyEventDto>> GetById(Guid id)
    {
        var query = new GetFamilyEventByIdQuery { Id = id };
        var result = await _mediator.Send(query);
        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet("family/{familyId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FamilyEventDto>>> GetEventsByFamily(
        Guid familyId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = false)
    {
        var query = new GetEventsByFamilyQuery
        {
            FamilyId = familyId,
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy,
            Descending = descending
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("person/{personId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FamilyEventDto>>> GetEventsByPerson(Guid personId)
    {
        var query = new GetEventsByPersonQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("timeline/{familyId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FamilyEventDto>>> GetTimeline(
        Guid familyId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new GetEventTimelineQuery
        {
            FamilyId = familyId,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("type/{familyId}/{eventType}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FamilyEventDto>>> GetEventsByType(
        Guid familyId,
        int eventType)
    {
        if (!Enum.IsDefined(typeof(FamilyTree.Domain.Enums.EventType), eventType))
            return BadRequest("Invalid event type");

        var query = new GetEventsByTypeQuery
        {
            FamilyId = familyId,
            EventType = (FamilyTree.Domain.Enums.EventType)eventType
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FamilyEventDto>> Create([FromBody] CreateFamilyEventCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FamilyEventDto>> Update(Guid id, [FromBody] UpdateFamilyEventCommand command)
    {
        if (id != command.Id)
            return BadRequest("ID mismatch");

        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var command = new DeleteFamilyEventCommand { Id = id };
        await _mediator.Send(command);
        return NoContent();
    }
}
