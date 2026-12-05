using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
[ApiVersion("1.0")]
public class PersonsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PersonsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> CreatePerson([FromBody] CreatePersonDto dto)
    {
        var command = new CreatePersonCommand
        {
            FamilyId = dto.FamilyId,
            BirthFamilyId = dto.BirthFamilyId ?? dto.FamilyId,
            OriginalFamilyId = dto.OriginalFamilyId ?? dto.BirthFamilyId ?? dto.FamilyId,
            FirstName = dto.FirstName,
            MiddleName = dto.MiddleName,
            LastName = dto.LastName,
            Gender = dto.Gender,
            DateOfBirth = dto.DateOfBirth,
            DateOfBirthPrecision = dto.DateOfBirthPrecision,
            PlaceOfBirth = dto.PlaceOfBirth,
            DateOfDeath = dto.DateOfDeath,
            DateOfDeathPrecision = dto.DateOfDeathPrecision,
            IsDeceased = dto.IsDeceased,
            PlaceOfDeath = dto.PlaceOfDeath,
            Biography = dto.Biography,
            Occupation = dto.Occupation,
            Education = dto.Education,
            Photo = dto.Photo,
            Notes = dto.Notes,
            Email = dto.Email,
            Phone = dto.Phone,
            ProfileImage = dto.ProfileImage,
            IsAlive = dto.IsAlive,
            Visibility = dto.Visibility,
            HideDateOfBirth = dto.HideDateOfBirth,
            HidePhone = dto.HidePhone,
            HideEmail = dto.HideEmail,
            HideAddress = dto.HideAddress,
            HideDocuments = dto.HideDocuments,
            HideProfile = dto.HideProfile,
            ConfirmPossibleDuplicate = dto.ConfirmPossibleDuplicate
        };
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetPerson), new { id = result.Id }, result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetPerson(Guid id)
    {
        var query = new GetPersonByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllPersons(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = false,
        [FromQuery] Guid? familyId = null,
        [FromQuery] string? search = null)
    {
        var query = new GetAllPersonsQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SortBy = sortBy,
            Descending = descending,
            FamilyId = familyId,
            Search = search
        };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("family/{familyId}")]
    public async Task<IActionResult> GetPersonsByFamily(Guid familyId)
    {
        var query = new GetPersonsByFamilyQuery { FamilyId = familyId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePerson(Guid id, [FromBody] UpdatePersonDto dto)
    {
        var command = new UpdatePersonCommand
        {
            Id = id,
            FamilyId = dto.FamilyId,
            BirthFamilyId = dto.BirthFamilyId,
            OriginalFamilyId = dto.OriginalFamilyId ?? dto.BirthFamilyId,
            FirstName = dto.FirstName,
            MiddleName = dto.MiddleName,
            LastName = dto.LastName,
            Gender = dto.Gender,
            DateOfBirth = dto.DateOfBirth,
            DateOfBirthPrecision = dto.DateOfBirthPrecision,
            PlaceOfBirth = dto.PlaceOfBirth,
            DateOfDeath = dto.DateOfDeath,
            DateOfDeathPrecision = dto.DateOfDeathPrecision,
            IsDeceased = dto.IsDeceased,
            PlaceOfDeath = dto.PlaceOfDeath,
            Biography = dto.Biography,
            Occupation = dto.Occupation,
            Education = dto.Education,
            Photo = dto.Photo,
            Notes = dto.Notes,
            Email = dto.Email,
            Phone = dto.Phone,
            ProfileImage = dto.ProfileImage,
            IsAlive = dto.IsAlive,
            Visibility = dto.Visibility,
            HideDateOfBirth = dto.HideDateOfBirth,
            HidePhone = dto.HidePhone,
            HideEmail = dto.HideEmail,
            HideAddress = dto.HideAddress,
            HideDocuments = dto.HideDocuments,
            HideProfile = dto.HideProfile,
            ConfirmPossibleDuplicate = dto.ConfirmPossibleDuplicate
        };
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePerson(Guid id)
    {
        var command = new DeletePersonCommand { Id = id };
        var result = await _mediator.Send(command);
        return Ok(new { success = result });
    }

    [HttpPost("{id}/restore")]
    public async Task<IActionResult> RestorePerson(Guid id)
    {
        var result = await _mediator.Send(new RestorePersonCommand { Id = id });
        return Ok(new { success = result });
    }

    [HttpGet("lifecycle-check")]
    public async Task<IActionResult> CheckPersonLifecycle(
        [FromQuery] Guid familyId,
        [FromQuery] string firstName,
        [FromQuery] string? lastName,
        [FromQuery] DateTime? dateOfBirth,
        [FromQuery] DatePrecision dateOfBirthPrecision = DatePrecision.Exact,
        [FromQuery] DateTime? dateOfDeath = null,
        [FromQuery] DatePrecision dateOfDeathPrecision = DatePrecision.Exact,
        [FromQuery] bool isDeceased = false,
        [FromQuery] Guid? personId = null)
    {
        var result = await _mediator.Send(new CheckPersonLifecycleQuery
        {
            FamilyId = familyId,
            PersonId = personId,
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = dateOfBirth,
            DateOfBirthPrecision = dateOfBirthPrecision,
            DateOfDeath = dateOfDeath,
            DateOfDeathPrecision = dateOfDeathPrecision,
            IsDeceased = isDeceased
        });
        return Ok(result);
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchPersons([FromQuery] string term)
    {
        var query = new SearchPersonsByNameQuery { FirstName = term, LastName = term };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("{personId}/ancestors")]
    public async Task<IActionResult> GetAncestors(Guid personId)
    {
        var query = new GetAncestorsQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("{personId}/ancestor-generations")]
    public async Task<IActionResult> GetAncestorGenerations(Guid personId, [FromQuery] int maxGenerations = 5)
    {
        var result = await _mediator.Send(new GetAncestorGenerationsQuery
        {
            PersonId = personId,
            MaxGenerations = maxGenerations
        });
        return Ok(result);
    }

    [HttpGet("{personId}/descendants")]
    public async Task<IActionResult> GetDescendants(Guid personId)
    {
        var query = new GetDescendantsQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("{personId}/family-network")]
    public async Task<IActionResult> GetFamilyNetwork(Guid personId, [FromQuery] int maxDepth = 3, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetFamilyNetworkQuery { PersonId = personId, MaxDepth = maxDepth }, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{personId}/tree")]
    public async Task<IActionResult> GetPersonTree(Guid personId, [FromQuery] string direction = "both", [FromQuery] int generations = 3, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetPersonTreeQuery
        {
            PersonId = personId,
            Direction = direction,
            Generations = generations
        }, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{personId}/descendant-generations")]
    public async Task<IActionResult> GetDescendantGenerations(Guid personId, [FromQuery] int maxGenerations = 5)
    {
        var result = await _mediator.Send(new GetDescendantGenerationsQuery
        {
            PersonId = personId,
            MaxGenerations = maxGenerations
        });
        return Ok(result);
    }

    [HttpGet("{personId}/siblings")]
    public async Task<IActionResult> GetSiblings(Guid personId)
    {
        var query = new GetSiblingsQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("{personId}/spouse")]
    public async Task<IActionResult> GetSpouse(Guid personId, [FromQuery] DateTime? asOfDate = null)
    {
        var result = await _mediator.Send(new GetSpouseQuery { PersonId = personId, AsOfDate = asOfDate });
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("{personId}/cousins")]
    public async Task<IActionResult> GetCousins(Guid personId)
    {
        var query = new GetCousinQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }
}
