using Asp.Versioning;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public sealed class FamilyContributionsController : ControllerBase
{
    private readonly FamilyTreeDbContext _dbContext;
    private readonly IFamilyAccessService _familyAccessService;

    public FamilyContributionsController(FamilyTreeDbContext dbContext, IFamilyAccessService familyAccessService)
    {
        _dbContext = dbContext;
        _familyAccessService = familyAccessService;
    }

    [HttpPost("family/{familyId:guid}")]
    public async Task<IActionResult> Submit(Guid familyId, [FromBody] PersonContributionInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var access = await GetAccess(familyId, userId, cancellationToken);
        if (access is null) return NotFound();
        if (access.Value > FamilyAccessLevel.Contributor) return Forbid();

        var firstName = input.FirstName?.Trim();
        var lastName = input.LastName?.Trim();
        if (string.IsNullOrWhiteSpace(firstName) || firstName.Length > 50 ||
            string.IsNullOrWhiteSpace(lastName) || lastName.Length > 50 ||
            input.MiddleName?.Length > 50 || input.Notes?.Length > 1000)
            return BadRequest(new { message = "First and last names are required and must fit the supported field lengths." });

        var proposal = new PersonContributionInput
        {
            FirstName = firstName,
            MiddleName = string.IsNullOrWhiteSpace(input.MiddleName) ? null : input.MiddleName.Trim(),
            LastName = lastName,
            Gender = input.Gender,
            DateOfBirth = input.DateOfBirth,
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim()
        };
        var contribution = new FamilyContribution
        {
            Id = Guid.NewGuid(),
            FamilyId = familyId,
            SubmittedByUserId = userId,
            ProposalType = "PersonCreate",
            ProposedData = JsonSerializer.Serialize(proposal),
            Status = ContributionStatus.Pending,
            SubmittedAt = DateTime.UtcNow,
            CreatedDate = DateTime.UtcNow
        };
        _dbContext.FamilyContributions.Add(contribution);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetByFamily), new { familyId }, new
        {
            contribution.Id, contribution.FamilyId, contribution.Status, contribution.SubmittedAt
        });
    }

    [HttpGet("family/{familyId:guid}")]
    public async Task<IActionResult> GetByFamily(Guid familyId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var access = await GetAccess(familyId, userId, cancellationToken);
        if (access is null) return NotFound();
        var query = _dbContext.FamilyContributions.AsNoTracking()
            .Where(item => item.FamilyId == familyId);
        if (access.Value > FamilyAccessLevel.Editor)
            query = query.Where(item => item.SubmittedByUserId == userId);

        var canReview = access.Value <= FamilyAccessLevel.Editor;
        var items = await query.OrderByDescending(item => item.SubmittedAt)
            .Take(200)
            .Select(item => new
            {
                item.Id, item.FamilyId, item.SubmittedByUserId, item.ProposalType,
                item.ProposedData, item.Status, item.SubmittedAt,
                item.ReviewedByUserId, item.ReviewedAt, item.ReviewNote
            })
            .ToListAsync(cancellationToken);
        return Ok(new { canReview, contributions = items });
    }

    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, [FromBody] ReviewContributionInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var contribution = await _dbContext.FamilyContributions
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (contribution == null) return NotFound();

        var access = await GetAccess(contribution.FamilyId, userId, cancellationToken);
        if (access is null) return NotFound();
        if (access > FamilyAccessLevel.Editor) return Forbid();
        if (contribution.Status != ContributionStatus.Pending)
            return Conflict(new { message = "This contribution has already been reviewed." });

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (input.Approve)
        {
            if (!string.Equals(contribution.ProposalType, "PersonCreate", StringComparison.Ordinal))
                return BadRequest(new { message = "This contribution type is not supported." });
            var proposal = JsonSerializer.Deserialize<PersonContributionInput>(contribution.ProposedData);
            if (proposal == null) return BadRequest(new { message = "The contribution data is invalid." });

            _dbContext.Persons.Add(new Person
            {
                Id = Guid.NewGuid(),
                FamilyId = contribution.FamilyId,
                FirstName = proposal.FirstName,
                MiddleName = proposal.MiddleName,
                LastName = proposal.LastName,
                Gender = proposal.Gender,
                DateOfBirth = proposal.DateOfBirth,
                Notes = proposal.Notes,
                IsAlive = true,
                CreatedDate = DateTime.UtcNow
            });
            contribution.Status = ContributionStatus.Approved;
        }
        else
        {
            contribution.Status = ContributionStatus.Rejected;
        }

        contribution.ReviewedByUserId = userId;
        contribution.ReviewedAt = DateTime.UtcNow;
        contribution.ReviewNote = string.IsNullOrWhiteSpace(input.ReviewNote) ? null : input.ReviewNote.Trim();
        if (contribution.ReviewNote?.Length > 1000)
            return BadRequest(new { message = "Review notes must be 1000 characters or fewer." });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { contribution.Id, contribution.Status, contribution.ReviewedAt });
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private Task<FamilyAccessLevel?> GetAccess(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
        User.IsInRole("Admin")
            ? Task.FromResult<FamilyAccessLevel?>(FamilyAccessLevel.FamilyOwner)
            : _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
}

public sealed class PersonContributionInput
{
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Notes { get; set; }
}

public sealed class ReviewContributionInput
{
    public bool Approve { get; set; }
    public string? ReviewNote { get; set; }
}
