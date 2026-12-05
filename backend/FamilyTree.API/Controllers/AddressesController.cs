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
public class AddressesController : ControllerBase
{
    private readonly IMediator _mediator;

    public AddressesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAddress([FromBody] CreateAddressDto dto)
    {
        var command = new CreateAddressCommand
        {
            PersonId = dto.PersonId,
            AddressLine1 = dto.AddressLine1,
            AddressLine2 = dto.AddressLine2,
            City = dto.City,
            State = dto.State,
            Country = dto.Country,
            PostalCode = dto.PostalCode
        };
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetAddressesByPerson), new { personId = result.PersonId }, result);
    }

    [HttpGet("person/{personId}")]
    public async Task<IActionResult> GetAddressesByPerson(Guid personId)
    {
        var query = new GetAddressesByPersonQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAddress(Guid id, [FromBody] UpdateAddressDto dto)
    {
        var command = new UpdateAddressCommand
        {
            Id = id,
            AddressLine1 = dto.AddressLine1,
            AddressLine2 = dto.AddressLine2,
            City = dto.City,
            State = dto.State,
            Country = dto.Country,
            PostalCode = dto.PostalCode
        };
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAddress(Guid id)
    {
        var command = new DeleteAddressCommand { Id = id };
        var result = await _mediator.Send(command);
        return Ok(new { success = result });
    }
}
