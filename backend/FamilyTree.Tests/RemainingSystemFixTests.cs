using AutoMapper;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Handlers.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Mappings;
using FamilyTree.Application.Rules;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FamilyTree.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FamilyTree.Tests;

public class RemainingSystemFixTests
{
    [Fact]
    public void RelationshipNormalizer_UsesParentToChildDirectionAndCanonicalSiblingOrder()
    {
        var parentId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var childLink = RelationshipNormalizer.Normalize(childId, parentId, RelationshipType.Son);
        var siblingLink = RelationshipNormalizer.Normalize(childId, parentId, RelationshipType.HalfSister);

        childLink.PersonId.Should().Be(parentId);
        childLink.RelatedPersonId.Should().Be(childId);
        childLink.Category.Should().Be(RelationshipCategory.ParentChild);
        childLink.Subtype.Should().Be(RelationshipSubtype.Biological);
        siblingLink.PersonId.CompareTo(siblingLink.RelatedPersonId).Should().BeLessThan(0);
        siblingLink.Subtype.Should().Be(RelationshipSubtype.HalfSibling);
        var spouse = () => RelationshipNormalizer.Normalize(parentId, childId, RelationshipType.Spouse);
        spouse.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task CreateMarriage_RestoresMarriageMembershipForCrossFamilyParticipant()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var selectedFamily = NewFamily("Selected");
        var otherFamily = NewFamily("Other");
        var first = NewPerson("First", selectedFamily.Id);
        var second = NewPerson("Second", otherFamily.Id);
        var oldMembership = new PersonFamilyMembership
        {
            Id = Guid.NewGuid(),
            PersonId = second.Id,
            FamilyId = selectedFamily.Id,
            MembershipType = MembershipType.Lineage,
            EndDate = DateTime.UtcNow.AddDays(-1),
            IsDeleted = true
        };
        context.Families.AddRange(selectedFamily, otherFamily);
        context.Persons.AddRange(first, second);
        context.PersonFamilyMemberships.Add(oldMembership);
        await context.SaveChangesAsync();

        var handler = new CreateMarriageCommandHandler(unitOfWork, CreateMapper());
        await handler.Handle(new CreateMarriageCommand
        {
            FamilyId = selectedFamily.Id,
            Person1Id = first.Id,
            Person2Id = second.Id,
            MarriageDate = new DateTime(2020, 1, 1)
        }, CancellationToken.None);

        oldMembership.IsDeleted.Should().BeFalse();
        oldMembership.MembershipType.Should().Be(MembershipType.Marriage);
        oldMembership.EndDate.Should().BeNull();
        (await context.Marriages.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task CreateMarriage_AddsMarriageMembershipForCrossFamilyParticipant()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var selectedFamily = NewFamily("Selected");
        var otherFamily = NewFamily("Other");
        var first = NewPerson("First", selectedFamily.Id);
        var second = NewPerson("Second", otherFamily.Id);
        context.Families.AddRange(selectedFamily, otherFamily);
        context.Persons.AddRange(first, second);
        await context.SaveChangesAsync();

        var handler = new CreateMarriageCommandHandler(unitOfWork, CreateMapper());
        await handler.Handle(new CreateMarriageCommand
        {
            FamilyId = selectedFamily.Id,
            Person1Id = first.Id,
            Person2Id = second.Id
        }, CancellationToken.None);

        var membership = await context.PersonFamilyMemberships.SingleAsync();
        membership.PersonId.Should().Be(second.Id);
        membership.FamilyId.Should().Be(selectedFamily.Id);
        membership.MembershipType.Should().Be(MembershipType.Marriage);
    }

    [Fact]
    public async Task CreateMarriage_RejectsOverlappingMarriageWithDifferentFormerSpouse()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily("Marriage overlap");
        var person = NewPerson("Person", family.Id);
        var formerSpouse = NewPerson("Former", family.Id);
        var proposedSpouse = NewPerson("Proposed", family.Id);
        context.Families.Add(family);
        context.Persons.AddRange(person, formerSpouse, proposedSpouse);
        context.Marriages.Add(new Marriage
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            Person1Id = person.Id,
            Person2Id = formerSpouse.Id,
            MarriageDate = new DateTime(2010, 5, 1),
            EndDate = new DateTime(2020, 5, 1),
            CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var handler = new CreateMarriageCommandHandler(unitOfWork, CreateMapper());
        var overlapping = () => handler.Handle(new CreateMarriageCommand
        {
            FamilyId = family.Id,
            Person1Id = person.Id,
            Person2Id = proposedSpouse.Id,
            MarriageDate = new DateTime(2018, 1, 1)
        }, CancellationToken.None);

        await overlapping.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("A participant already has a marriage during the requested date range.");

        var invalidRange = () => handler.Handle(new CreateMarriageCommand
        {
            FamilyId = family.Id,
            Person1Id = person.Id,
            Person2Id = proposedSpouse.Id,
            MarriageDate = new DateTime(2021, 1, 1),
            EndDate = new DateTime(2020, 1, 1)
        }, CancellationToken.None);

        await invalidRange.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Marriage end date cannot be earlier than the marriage date.");
    }

    [Fact]
    public async Task CreateLocation_AssignsOwningFamilyAndRejectsUnrelatedPerson()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var family = NewFamily("Location");
        var unrelatedFamily = NewFamily("Unrelated");
        var person = NewPerson("Person", unrelatedFamily.Id);
        context.Families.AddRange(family, unrelatedFamily);
        context.Persons.Add(person);
        await context.SaveChangesAsync();

        var handler = new CreateLocationCommandHandler(unitOfWork, CreateMapper());
        var invalid = () => handler.Handle(new CreateLocationCommand
        {
            FamilyId = family.Id,
            PersonId = person.Id,
            LocationName = "Home"
        }, CancellationToken.None);
        await invalid.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The selected person must belong to the location's family.");

        var created = await handler.Handle(new CreateLocationCommand
        {
            FamilyId = family.Id,
            LocationName = "Family home"
        }, CancellationToken.None);
        (await context.Locations.SingleAsync(location => location.Id == created.Id)).FamilyId.Should().Be(family.Id);
    }

    [Fact]
    public async Task RefreshSession_RotatesTokensAndRevokesSessionOnReuse()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "refresh@example.test",
            PasswordHash = "hash",
            FirstName = "Refresh",
            LastName = "User",
            IsActive = true
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        var jwt = new FakeJwtTokenService();
        var handler = new RefreshSessionCommandHandler(unitOfWork, jwt);
        var originalToken = jwt.GenerateRefreshToken();
        await context.RefreshTokens.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = Guid.NewGuid(),
            TokenHash = jwt.HashRefreshToken(originalToken),
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var refreshed = await handler.Handle(new RefreshSessionCommand { RefreshToken = originalToken }, CancellationToken.None);
        refreshed.RefreshToken.Should().NotBe(originalToken);
        (await context.RefreshTokens.SingleAsync(token => token.TokenHash == originalToken)).RevokedAt.Should().NotBeNull();
        var replacement = await context.RefreshTokens.SingleAsync(token => token.TokenHash == refreshed.RefreshToken);
        replacement.RevokedAt.Should().BeNull();

        var replay = () => handler.Handle(new RefreshSessionCommand { RefreshToken = originalToken }, CancellationToken.None);
        await replay.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Refresh token reuse detected. Please sign in again.");
        (await context.RefreshTokens.SingleAsync(token => token.Id == replacement.Id)).RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task AnniversaryJob_UsesLocalLeapDayAndOnlyNotifiesVisibleFamilyUsersOnce()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        var owner = NewUser("anniversary-owner");
        var shared = NewUser("anniversary-shared");
        var unrelated = NewUser("anniversary-unrelated");
        var family = NewFamily("Anniversary");
        family.OwnerId = owner.Id;
        family.IsPrivate = true;
        family.TimeZoneId = "America/Los_Angeles";
        var first = NewPerson("First", family.Id);
        var second = NewPerson("Second", family.Id);
        context.Users.AddRange(owner, shared, unrelated);
        context.Families.Add(family);
        context.Persons.AddRange(first, second);
        context.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = shared.Id,
            AccessLevel = FamilyAccessLevel.Viewer,
            ExpiryDate = new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc)
        });
        context.Marriages.Add(new Marriage
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            Person1Id = first.Id,
            Person2Id = second.Id,
            MarriageDate = new DateTime(2016, 2, 29),
            MarriageType = MarriageType.Civil,
            CreatedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var notifications = new CollectingNotificationService();
        var job = new FamilyBackgroundJobs(
            context,
            NullLogger<FamilyBackgroundJobs>.Instance,
            new[] { notifications },
            new FixedTimeProvider(new DateTimeOffset(2026, 3, 1, 7, 30, 0, TimeSpan.Zero)));

        await job.SendAnniversaryNotifications();
        await job.SendAnniversaryNotifications();

        notifications.Messages.Select(message => message.UserId)
            .Should().BeEquivalentTo(new Guid?[] { owner.Id, shared.Id });
        var stored = await context.Notifications.ToListAsync();
        stored.Should().HaveCount(2);
        stored.Should().OnlyContain(notification => notification.OccurrenceDate == new DateOnly(2026, 2, 28));
    }

    private static Mapper CreateMapper() =>
        new(new MapperConfiguration(configuration => configuration.AddProfile<MappingProfile>()));

    private static Family NewFamily(string name) => new()
    {
        Id = Guid.NewGuid(),
        FamilyName = name,
        FamilyCode = $"{name}-{Guid.NewGuid():N}",
        OwnerId = Guid.NewGuid()
    };

    private static Person NewPerson(string firstName, Guid familyId) => new()
    {
        Id = Guid.NewGuid(),
        FamilyId = familyId,
        FirstName = firstName,
        LastName = "Test",
        Gender = Gender.Other,
        IsAlive = true
    };

    private static User NewUser(string name) => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{name}@example.test",
        PasswordHash = "hash",
        FirstName = name,
        LastName = "User",
        IsActive = true
    };

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        private int _tokenNumber;

        public string GenerateToken(User user, IReadOnlyCollection<string> roles) => $"access-{user.Id}";
        public string GenerateRefreshToken() => $"refresh-{Interlocked.Increment(ref _tokenNumber)}";
        public string HashRefreshToken(string token) => token;
    }

    private sealed class CollectingNotificationService : INotificationService
    {
        public string Channel => "test";
        public List<NotificationMessage> Messages { get; } = [];

        public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
