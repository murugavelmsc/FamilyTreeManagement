using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
[ApiVersion("1.0")]
public class FamiliesController : ControllerBase
{
    private readonly IMediator _mediator;

    public FamiliesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateFamily([FromBody] CreateFamilyDto dto)
    {
        var command = new CreateFamilyCommand
        {
            FamilyName = dto.FamilyName,
            Description = dto.Description,
            FamilyCode = dto.FamilyCode,
            Origin = dto.Origin,
            Country = dto.Country,
            Region = dto.Region,
            IsPrivate = dto.IsPrivate,
            TimeZoneId = dto.TimeZoneId
        };
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetFamily), new { id = result.Id }, result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetFamily(Guid id)
    {
        var query = new GetFamilyByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllFamilies(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = false,
        [FromQuery] string? search = null)
    {
        var query = new GetAllFamiliesQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy,
            Descending = descending,
            Search = search
        };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateFamily(Guid id, [FromBody] UpdateFamilyDto dto)
    {
        var command = new UpdateFamilyCommand
        {
            Id = id,
            FamilyName = dto.FamilyName,
            Description = dto.Description,
            FamilyCode = dto.FamilyCode,
            Origin = dto.Origin,
            Country = dto.Country,
            Region = dto.Region,
            IsPrivate = dto.IsPrivate,
            TimeZoneId = dto.TimeZoneId
        };
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFamily(Guid id)
    {
        var command = new DeleteFamilyCommand { Id = id };
        var result = await _mediator.Send(command);
        return Ok(new { success = result });
    }

    [HttpPost("{id}/restore")]
    public async Task<IActionResult> RestoreFamily(Guid id)
    {
        var result = await _mediator.Send(new RestoreFamilyCommand { Id = id });
        return Ok(new { success = result });
    }

    [HttpPost("{id}/transfer-ownership")]
    public async Task<IActionResult> TransferOwnership(Guid id, [FromBody] TransferFamilyOwnershipDto dto)
    {
        var result = await _mediator.Send(new TransferFamilyOwnershipCommand
        {
            Id = id,
            NewOwnerId = dto.NewOwnerId
        });
        return Ok(new { success = result });
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchFamilies([FromQuery] string searchTerm)
    {
        var query = new SearchFamiliesQuery { SearchTerm = searchTerm };
        var result = await _mediator.Send(query);
        return Ok(result);
    }
}
