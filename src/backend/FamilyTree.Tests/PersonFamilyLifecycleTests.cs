using FamilyTree.Application.Commands;
using FamilyTree.Application.Handlers.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Rules;
using FamilyTree.Application.Queries;
using FamilyTree.Application.Validators;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FamilyTree.Tests;

public class PersonFamilyLifecycleTests
{
    [Fact]
    public async Task DeleteAndRestorePerson_ShouldUseOneBatchForRelatedRecordsAndAuditBothActions()
    {
        var ownerId = Guid.NewGuid();
        await using var context = CreateContext(ownerId);
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily(ownerId);
        var person = NewPerson(family.Id, "Jamie");
        var relative = NewPerson(family.Id, "Taylor");
        var relationship = new PersonRelationship
        {
            Id = Guid.NewGuid(),
            PersonId = person.Id,
            RelatedPersonId = relative.Id,
            RelationshipType = RelationshipType.Sister
        };
        var marriage = new Marriage
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            Person1Id = person.Id,
            Person2Id = relative.Id
        };
        var familyEvent = new FamilyEvent
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            PersonId = person.Id,
            EventType = EventType.Birth,
            EventDate = new DateTime(1990, 1, 1),
            Title = "Birth"
        };

        context.AddRange(family, person, relative, relationship, marriage, familyEvent);
        await context.SaveChangesAsync();

        var handler = new DeletePersonCommandHandler(
            unitOfWork,
            currentUserService: new LifecycleCurrentUser(ownerId),
            familyAccessService: new LifecycleFamilyAccess());
        (await handler.Handle(new DeletePersonCommand { Id = person.Id }, CancellationToken.None)).Should().BeTrue();

        var deletedPerson = await context.Persons.IgnoreQueryFilters().SingleAsync(item => item.Id == person.Id);
        var deletedRelationship = await context.Relationships.IgnoreQueryFilters().SingleAsync(item => item.Id == relationship.Id);
        var deletedMarriage = await context.Marriages.IgnoreQueryFilters().SingleAsync(item => item.Id == marriage.Id);
        var deletedEvent = await context.FamilyEvents.IgnoreQueryFilters().SingleAsync(item => item.Id == familyEvent.Id);
        var batchId = deletedPerson.DeletionBatchId;
        batchId.Should().NotBeNull();
        deletedRelationship.DeletionBatchId.Should().Be(batchId);
        deletedMarriage.DeletionBatchId.Should().Be(batchId);
        deletedEvent.DeletionBatchId.Should().Be(batchId);

        var restore = new RestorePersonCommandHandler(
            unitOfWork,
            currentUserService: new LifecycleCurrentUser(ownerId),
            familyAccessService: new LifecycleFamilyAccess());
        (await restore.Handle(new RestorePersonCommand { Id = person.Id }, CancellationToken.None)).Should().BeTrue();

        (await context.Persons.SingleAsync(item => item.Id == person.Id)).IsDeleted.Should().BeFalse();
        (await context.Relationships.SingleAsync(item => item.Id == relationship.Id)).IsDeleted.Should().BeFalse();
        (await context.Marriages.SingleAsync(item => item.Id == marriage.Id)).IsDeleted.Should().BeFalse();
        (await context.FamilyEvents.SingleAsync(item => item.Id == familyEvent.Id)).IsDeleted.Should().BeFalse();
        (await context.AuditLogs.AnyAsync(log => log.EntityName == nameof(Person) && log.EntityId == person.Id && log.Action == AuditAction.Restore))
            .Should().BeTrue();
    }

    [Fact]
    public async Task DeleteFamily_ShouldRequireReassignmentForPeopleWithOtherFamilyMemberships()
    {
        var ownerId = Guid.NewGuid();
        await using var context = CreateContext(ownerId);
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily(ownerId);
        var otherFamily = NewFamily(ownerId);
        var person = NewPerson(family.Id, "Alex");
        var primaryMembership = new PersonFamilyMembership
        {
            Id = Guid.NewGuid(),
            PersonId = person.Id,
            FamilyId = family.Id,
            IsPrimary = true
        };
        var otherMembership = new PersonFamilyMembership
        {
            Id = Guid.NewGuid(),
            PersonId = person.Id,
            FamilyId = otherFamily.Id,
            IsPrimary = false
        };
        context.AddRange(family, otherFamily, person, primaryMembership, otherMembership);
        await context.SaveChangesAsync();

        var delete = new DeleteFamilyCommandHandler(
            unitOfWork,
            currentUserService: new LifecycleCurrentUser(ownerId));
        var act = () => delete.Handle(new DeleteFamilyCommand { Id = family.Id }, CancellationToken.None);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Reassign each person's primary family*");

        person.FamilyId = otherFamily.Id;
        primaryMembership.IsPrimary = false;
        otherMembership.IsPrimary = true;
        await context.SaveChangesAsync();

        (await delete.Handle(new DeleteFamilyCommand { Id = family.Id }, CancellationToken.None)).Should().BeTrue();
        (await context.Persons.SingleAsync(item => item.Id == person.Id)).FamilyId.Should().Be(otherFamily.Id);

        var restore = new RestoreFamilyCommandHandler(
            unitOfWork,
            currentUserService: new LifecycleCurrentUser(ownerId));
        (await restore.Handle(new RestoreFamilyCommand { Id = family.Id }, CancellationToken.None)).Should().BeTrue();
        (await context.Families.SingleAsync(item => item.Id == family.Id)).IsDeleted.Should().BeFalse();
        (await context.Persons.SingleAsync(item => item.Id == person.Id)).FamilyId.Should().Be(otherFamily.Id);
    }

    [Fact]
    public void PersonValidator_ShouldApplyDateChecksAtTheSuppliedPrecision()
    {
        var validator = new CreatePersonCommandValidator();
        var nextMonth = DateTime.UtcNow.Date.AddMonths(1);
        var familyId = Guid.NewGuid();

        validator.Validate(new CreatePersonCommand
        {
            FamilyId = familyId,
            FirstName = "Future",
            DateOfBirth = nextMonth,
            DateOfBirthPrecision = DatePrecision.MonthYear
        }).IsValid.Should().BeFalse();

        validator.Validate(new CreatePersonCommand
        {
            FamilyId = familyId,
            FirstName = "Unknown",
            DateOfBirth = DateTime.UtcNow.AddYears(5),
            DateOfBirthPrecision = DatePrecision.Unknown
        }).IsValid.Should().BeTrue();

        PersonLifecycleRules.LifespanExceeds120Years(
            new DateTime(1800, 1, 1),
            DatePrecision.YearOnly,
            null,
            DatePrecision.Exact).Should().BeTrue();
    }

    [Fact]
    public async Task CreatePerson_ShouldCreateExactlyOnePrimaryMembership()
    {
        var ownerId = Guid.NewGuid();
        await using var context = CreateContext(ownerId);
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily(ownerId);
        context.Families.Add(family);
        await context.SaveChangesAsync();
        var mapper = new AutoMapper.Mapper(new AutoMapper.MapperConfiguration(cfg =>
            cfg.AddProfile<FamilyTree.Application.Mappings.MappingProfile>()));

        var handler = new CreatePersonCommandHandler(unitOfWork, mapper);
        var result = await handler.Handle(new CreatePersonCommand
        {
            FamilyId = family.Id,
            FirstName = "Primary",
            LastName = "Member",
            Gender = Gender.Unknown,
            DateOfDeath = new DateTime(2000, 1, 1),
            IsDeceased = false
        }, CancellationToken.None);

        var membership = await context.PersonFamilyMemberships.SingleAsync(item => item.PersonId == result.Id);
        membership.IsPrimary.Should().BeTrue();
        membership.FamilyId.Should().Be(family.Id);
        (await context.Persons.SingleAsync(item => item.Id == result.Id)).IsDeceased.Should().BeTrue();
    }

    [Fact]
    public async Task TransferOwnership_ShouldMoveOwnerAccessAndRetainThePreviousOwnerAsFamilyAdmin()
    {
        var oldOwnerId = Guid.NewGuid();
        var newOwnerId = Guid.NewGuid();
        await using var context = CreateContext(oldOwnerId);
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily(oldOwnerId);
        var oldOwnerShare = new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = oldOwnerId,
            AccessLevel = FamilyAccessLevel.FamilyOwner,
            SharedDate = DateTime.UtcNow
        };
        context.AddRange(
            family,
            oldOwnerShare,
            new User { Id = newOwnerId, Email = "new-owner@example.com", IsActive = true });
        await context.SaveChangesAsync();

        var handler = new TransferFamilyOwnershipCommandHandler(
            unitOfWork,
            new LifecycleCurrentUser(oldOwnerId));
        (await handler.Handle(new TransferFamilyOwnershipCommand
        {
            Id = family.Id,
            NewOwnerId = newOwnerId
        }, CancellationToken.None)).Should().BeTrue();

        (await context.Families.SingleAsync(item => item.Id == family.Id)).OwnerId.Should().Be(newOwnerId);
        (await context.FamilySharings.SingleAsync(item => item.SharedWithUserId == oldOwnerId))
            .AccessLevel.Should().Be(FamilyAccessLevel.FamilyAdmin);
        (await context.FamilySharings.SingleAsync(item => item.SharedWithUserId == newOwnerId))
            .AccessLevel.Should().Be(FamilyAccessLevel.FamilyOwner);
    }

    [Fact]
    public async Task LifecycleCheck_ShouldWarnAboutMatchingBirthYearNamesOnlyWithinTheSelectedFamily()
    {
        await using var context = CreateContext(Guid.NewGuid());
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily(Guid.NewGuid());
        var otherFamily = NewFamily(Guid.NewGuid());
        var matchingPerson = NewPerson(family.Id, "Jamie");
        matchingPerson.LastName = "Lee";
        matchingPerson.DateOfBirth = new DateTime(1980, 7, 18);
        matchingPerson.DateOfBirthPrecision = DatePrecision.MonthYear;
        var otherFamilyPerson = NewPerson(otherFamily.Id, "Jamie");
        otherFamilyPerson.LastName = "Lee";
        otherFamilyPerson.DateOfBirth = new DateTime(1980, 7, 18);
        context.AddRange(family, otherFamily, matchingPerson, otherFamilyPerson);
        await context.SaveChangesAsync();

        var handler = new CheckPersonLifecycleQueryHandler(unitOfWork);
        var result = await handler.Handle(new CheckPersonLifecycleQuery
        {
            FamilyId = family.Id,
            FirstName = "jamie",
            LastName = "LEE",
            DateOfBirth = new DateTime(1980, 1, 1),
            DateOfBirthPrecision = DatePrecision.YearOnly
        }, CancellationToken.None);

        result.PossibleDuplicateCount.Should().Be(1);
    }

    private static FamilyTreeDbContext CreateContext(Guid userId)
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FamilyTreeDbContext(options, new LifecycleCurrentUser(userId));
    }

    private static Family NewFamily(Guid ownerId) => new()
    {
        Id = Guid.NewGuid(),
        FamilyName = "Lifecycle Family",
        FamilyCode = $"FAM-{Guid.NewGuid():N}"[..16],
        OwnerId = ownerId
    };

    private static Person NewPerson(Guid familyId, string firstName) => new()
    {
        Id = Guid.NewGuid(),
        FamilyId = familyId,
        FirstName = firstName,
        LastName = "Test",
        Gender = Gender.Unknown,
        IsAlive = true
    };

    private sealed class LifecycleCurrentUser : ICurrentUserService
    {
        public LifecycleCurrentUser(Guid userId) => UserId = userId.ToString();

        public string UserId { get; }
        public string Email => "lifecycle@example.com";
    }

    private sealed class LifecycleFamilyAccess : IFamilyAccessService
    {
        public Task<FamilyAccessLevel?> GetAccessLevelAsync(Guid familyId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<FamilyAccessLevel?>(FamilyAccessLevel.FamilyOwner);
    }
}
