using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Queries;
using FamilyTree.Application.Rules;
using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
[ApiVersion("1.0")]
public class RelationshipsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly FamilyTreeDbContext _dbContext;

    public RelationshipsController(IMediator mediator, FamilyTreeDbContext dbContext)
    {
        _mediator = mediator;
        _dbContext = dbContext;
    }

    [HttpPost("person/{personId:guid}/add-related")]
    public async Task<IActionResult> AddRelatedPerson(Guid personId, [FromBody] AddRelatedPersonDto dto)
    {
        var result = await _mediator.Send(new AddRelatedPersonCommand
        {
            FamilyId = dto.FamilyId,
            ExistingPersonId = personId,
            FirstName = dto.FirstName,
            MiddleName = dto.MiddleName,
            LastName = dto.LastName,
            Gender = dto.Gender,
            RelationshipType = dto.RelationshipType
        });
        return Ok(result);
    }

    [HttpPost("person/{personId:guid}/add-child")]
    public async Task<IActionResult> AddChild(Guid personId, [FromBody] AddChildDto dto)
    {
        var result = await _mediator.Send(new AddChildWithParentsCommand
        {
            FamilyId = dto.FamilyId,
            FirstParentId = personId,
            SecondParentId = dto.SecondParentId,
            FirstName = dto.FirstName,
            MiddleName = dto.MiddleName,
            LastName = dto.LastName,
            Gender = dto.Gender,
            BirthDate = dto.BirthDate
        });
        return Ok(result);
    }

    [HttpPost("person/{personId:guid}/confirm-relationships")]
    public async Task<IActionResult> ConfirmRelationships(Guid personId, [FromBody] ConfirmRelationshipsDto dto)
    {
        DebugFileLogger.Log($"INFO ConfirmRelationships request | PersonId={personId} | Count={dto?.ConfirmedRelationships?.Count ?? 0}");

        if (dto?.ConfirmedRelationships == null || dto.ConfirmedRelationships.Count == 0)
        {
            DebugFileLogger.Log($"WARN ConfirmRelationships validation | PersonId={personId} | Message=At least one confirmed relationship is required.");
            return BadRequest(new { message = "At least one confirmed relationship is required." });
        }

        var created = 0;
        foreach (var item in dto.ConfirmedRelationships)
        {
            try
            {
                DebugFileLogger.Log($"INFO ConfirmRelationships processing | PersonId={personId} | RelatedPersonId={item.RelatedPersonId} | RelationshipType={item.RelationshipType}");
                await _mediator.Send(new CreateRelationshipCommand
                {
                    PersonId = personId,
                    RelatedPersonId = item.RelatedPersonId,
                    RelationshipType = item.RelationshipType,
                    StartDate = item.StartDate,
                    EndDate = item.EndDate,
                    Notes = item.Notes
                });
                created++;
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                DebugFileLogger.Log($"WARN ConfirmRelationships duplicate | PersonId={personId} | RelatedPersonId={item.RelatedPersonId} | Message={ex.Message}");
                continue;
            }
            catch (Exception ex)
            {
                DebugFileLogger.Log($"ERROR ConfirmRelationships failed | PersonId={personId} | RelatedPersonId={item.RelatedPersonId} | Message={ex.Message}");
                throw;
            }
        }

        DebugFileLogger.Log($"INFO ConfirmRelationships complete | PersonId={personId} | Created={created}");
        return Ok(new { success = true, count = created });
    }

    [HttpPost]
    public async Task<IActionResult> CreateRelationship([FromBody] CreateRelationshipDto dto)
    {
        var command = new CreateRelationshipCommand
        {
            PersonId = dto.PersonId,
            RelatedPersonId = dto.RelatedPersonId,
            FromPersonId = dto.FromPersonId,
            ToPersonId = dto.ToPersonId,
            RelationshipType = dto.RelationshipType,
            RelationshipTypeId = dto.RelationshipTypeId > 0 ? dto.RelationshipTypeId : null,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Notes = dto.Notes
        };
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetRelationship), new { id = result.Id }, result);
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetRelationshipTypes()
    {
        var rows = await _dbContext.RelationshipTypes
            .OrderBy(rt => rt.RelationshipTypeId)
            .Select(rt => new
            {
                relationshipTypeId = rt.RelationshipTypeId,
                name = rt.Name,
                description = rt.Description,
                isDirectional = rt.IsDirectional
            })
            .ToListAsync();

        if (rows.Count > 0)
        {
            if (rows.All(row => row.relationshipTypeId != (int)FamilyTree.Domain.Enums.RelationshipType.Sibling))
            {
                rows.Add(new
                {
                    relationshipTypeId = (int)FamilyTree.Domain.Enums.RelationshipType.Sibling,
                    name = nameof(FamilyTree.Domain.Enums.RelationshipType.Sibling),
                    description = (string?)"Sibling link used when parents are not recorded.",
                    isDirectional = false
                });
            }
            return Ok(rows);
        }

        var fallback = Enum.GetValues<FamilyTree.Domain.Enums.RelationshipType>()
            .Select(type => new
            {
                relationshipTypeId = (int)type,
                name = type.ToString(),
                description = type.ToString(),
                isDirectional = true
            })
            .OrderBy(x => x.relationshipTypeId)
            .ToList();

        return Ok(fallback);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetRelationship(Guid id)
    {
        var query = new GetRelationshipByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet("person/{personId}")]
    public async Task<IActionResult> GetRelationshipsForPerson(Guid personId)
    {
        var query = new GetRelationshipsForPersonQuery { PersonId = personId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("between/{personId:guid}/{relatedPersonId:guid}")]
    public async Task<IActionResult> FindRelationship(Guid personId, Guid relatedPersonId)
    {
        var source = await _dbContext.Persons.AsNoTracking()
            .FirstOrDefaultAsync(person => person.Id == personId);
        var target = await _dbContext.Persons.AsNoTracking()
            .FirstOrDefaultAsync(person => person.Id == relatedPersonId);

        if (source == null || target == null || source.FamilyId != target.FamilyId)
            return NotFound(new { message = "Both people must belong to the same accessible family." });

        var familyPeople = await _dbContext.Persons.AsNoTracking()
            .Where(person => person.FamilyId == source.FamilyId)
            .ToListAsync();

        var familyPersonIds = familyPeople.Select(person => person.Id).ToList();
        var relationships = await _dbContext.Relationships.AsNoTracking()
            .Where(relationship =>
                familyPersonIds.Contains(relationship.PersonId) &&
                familyPersonIds.Contains(relationship.RelatedPersonId) &&
                (relationship.Category == FamilyTree.Domain.Enums.RelationshipCategory.ParentChild ||
                 relationship.Category == FamilyTree.Domain.Enums.RelationshipCategory.Sibling) &&
                (!relationship.EndDate.HasValue || relationship.EndDate > DateTime.UtcNow))
            .ToListAsync();

        var marriages = await _dbContext.Marriages.AsNoTracking()
            .Where(marriage =>
                marriage.FamilyId == source.FamilyId &&
                familyPersonIds.Contains(marriage.Person1Id) &&
                familyPersonIds.Contains(marriage.Person2Id) &&
                (!marriage.EndDate.HasValue || marriage.EndDate > DateTime.UtcNow))
            .ToListAsync();

        return Ok(RelationshipPathFinder.Find(personId, relatedPersonId, familyPeople, relationships, marriages));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRelationship(Guid id, [FromBody] UpdateRelationshipDto dto)
    {
        var command = new UpdateRelationshipCommand
        {
            Id = id,
            RelationshipType = dto.RelationshipType,
            RelationshipTypeId = dto.RelationshipTypeId > 0 ? dto.RelationshipTypeId : null,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Notes = dto.Notes
        };
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRelationship(Guid id)
    {
        var command = new DeleteRelationshipCommand { Id = id };
        var result = await _mediator.Send(command);
        return Ok(new { success = result });
    }

    [HttpGet("family/{familyId}/tree")]
    public async Task<IActionResult> GetFamilyTree(Guid familyId, [FromQuery] Guid? personId = null, [FromQuery] int depth = 2)
    {
        if (depth is < 1 or > 10)
        {
            return BadRequest(new { message = "Depth must be between 1 and 10." });
        }

        if (personId.HasValue && !await _dbContext.Persons.AsNoTracking().AnyAsync(item => item.Id == personId.Value && item.FamilyId == familyId))
        {
            return NotFound(new { message = "The focus person was not found in this family." });
        }

        var query = new GetFamilyTreeQuery { FamilyId = familyId, PersonId = personId, Depth = depth };
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("family/{familyId}/tree/ancestors")]
    public async Task<IActionResult> GetTreeAncestors(Guid familyId, [FromQuery] Guid personId, [FromQuery] int depth = 2)
    {
        return await GetFocusedTree(familyId, personId, "ancestors", depth);
    }

    [HttpGet("family/{familyId}/tree/descendants")]
    public async Task<IActionResult> GetTreeDescendants(Guid familyId, [FromQuery] Guid personId, [FromQuery] int depth = 2)
    {
        return await GetFocusedTree(familyId, personId, "descendants", depth);
    }

    private async Task<IActionResult> GetFocusedTree(Guid familyId, Guid personId, string direction, int depth)
    {
        if (depth is < 1 or > 10)
        {
            return BadRequest(new { message = "Depth must be between 1 and 10." });
        }

        var person = await _dbContext.Persons.AsNoTracking().FirstOrDefaultAsync(item => item.Id == personId && item.FamilyId == familyId);
        if (person == null)
        {
            return NotFound(new { message = "The focus person was not found in this family." });
        }

        var result = await _mediator.Send(new GetPersonTreeQuery
        {
            PersonId = personId,
            Direction = direction,
            Generations = depth
        });
        return Ok(result);
    }

    [HttpGet("family/{familyId}/hierarchy")]
    public async Task<IActionResult> GetFamilyHierarchy(Guid familyId)
    {
        var query = new GetFamilyHierarchyQuery { FamilyId = familyId };
        var result = await _mediator.Send(query);
        return Ok(result);
    }
}

public class AddRelatedPersonDto
{
    public Guid FamilyId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.Gender Gender { get; set; }
    public FamilyTree.Domain.Enums.RelationshipType RelationshipType { get; set; }
}

public class AddChildDto
{
    public Guid FamilyId { get; set; }
    public Guid SecondParentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.Gender Gender { get; set; }
    public DateTime? BirthDate { get; set; }
}

public class ConfirmRelationshipsDto
{
    public List<ConfirmedRelationshipItemDto> ConfirmedRelationships { get; set; } = new();
}

public class ConfirmedRelationshipItemDto
{
    public Guid RelatedPersonId { get; set; }
    public FamilyTree.Domain.Enums.RelationshipType RelationshipType { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}
