using FamilyTree.Application.Commands;
using FamilyTree.Application.Handlers.Commands;
using FamilyTree.Application.Handlers.Queries;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FamilyTree.Infrastructure.Services;
using FamilyTree.API.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xunit;

namespace FamilyTree.Tests;

public class DocumentedCoreBehaviorTests
{
    [Fact]
    public async Task GetCousins_ShouldDeriveAuntUncleFromSharedGrandparent()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);

        var grandparent = NewPerson("Grandparent");
        var parent = NewPerson("Parent");
        var aunt = NewPerson("Aunt");
        var person = NewPerson("Person");
        var cousin = NewPerson("Cousin");
        context.Persons.AddRange(grandparent, parent, aunt, person, cousin);
        context.Relationships.AddRange(
            ParentLink(person, parent),
            ParentLink(parent, grandparent),
            ParentLink(aunt, grandparent),
            ParentLink(cousin, aunt));
        await context.SaveChangesAsync();

        var handler = new GetCousinQueryHandler(
            unitOfWork,
            new AutoMapper.Mapper(new AutoMapper.MapperConfiguration(cfg =>
                cfg.AddProfile<FamilyTree.Application.Mappings.MappingProfile>())));

        var result = await handler.Handle(new GetCousinQuery { PersonId = person.Id }, CancellationToken.None);

        result.Should().ContainSingle().Which.Id.Should().Be(cousin.Id);
    }

    [Fact]
    public async Task GetPersonTree_ShouldNotTreatSpouseAsAncestor()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var person = NewPerson("Person");
        var spouse = NewPerson("Spouse");
        spouse.FamilyId = person.FamilyId;
        context.Persons.AddRange(person, spouse);
        context.Relationships.Add(new Relationship
        {
            Id = Guid.NewGuid(),
            PersonId = person.Id,
            RelatedPersonId = spouse.Id,
            RelationshipType = RelationshipType.Spouse
        });
        await context.SaveChangesAsync();

        var service = new FamilyTreeQueryService(unitOfWork, null);
        var result = await service.GetPersonTreeAsync(person.Id, "ancestors", 3, CancellationToken.None);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));

        json.RootElement.GetProperty("nodes").GetArrayLength().Should().Be(1);
        json.RootElement.GetProperty("edges").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task GetFamilyTree_ShouldRedactRestrictedProfilesFromViewer()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var ownerId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var family = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = "Private family",
            FamilyCode = Guid.NewGuid().ToString("N"),
            OwnerId = ownerId,
            IsPrivate = true
        };
        var person = NewPerson("Private");
        person.FamilyId = family.Id;
        person.Visibility = PersonVisibility.Restricted;
        person.Phone = "555-0100";
        context.Families.Add(family);
        context.Persons.Add(person);
        context.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = viewerId,
            AccessLevel = FamilyAccessLevel.Viewer,
            SharedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var service = new FamilyTreeQueryService(
            unitOfWork,
            null,
            currentUserService: new TestCurrentUserService(viewerId),
            familyAccessService: new FamilyAccessService(context));
        var result = await service.GetTreeAsync(family.Id, CancellationToken.None);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));

        var node = json.RootElement.GetProperty("nodes")[0];
        node.GetProperty("name").GetString().Should().Be("Private person");
        node.GetProperty("attributes").GetProperty("phone").GetString().Should().BeEmpty();
    }

    [Fact]
    public async Task GetPersonTree_ShouldNotReturnRestrictedRootToViewer()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var ownerId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var family = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = "Private family",
            FamilyCode = Guid.NewGuid().ToString("N"),
            OwnerId = ownerId,
            IsPrivate = true
        };
        var person = NewPerson("Private");
        person.FamilyId = family.Id;
        person.Visibility = PersonVisibility.Restricted;
        context.Families.Add(family);
        context.Persons.Add(person);
        context.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = viewerId,
            AccessLevel = FamilyAccessLevel.Viewer,
            SharedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var service = new FamilyTreeQueryService(
            unitOfWork,
            null,
            currentUserService: new TestCurrentUserService(viewerId),
            familyAccessService: new FamilyAccessService(context));

        var act = () => service.GetPersonTreeAsync(person.Id, "ancestors", 3, CancellationToken.None);
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GlobalSearch_ShouldNotReturnRestrictedPersonsToViewer()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var ownerId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var family = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = "Private family",
            FamilyCode = Guid.NewGuid().ToString("N"),
            OwnerId = ownerId,
            IsPrivate = true
        };
        var person = NewPerson("Private");
        person.FamilyId = family.Id;
        person.Visibility = PersonVisibility.Restricted;
        context.Families.Add(family);
        context.Persons.Add(person);
        context.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = viewerId,
            AccessLevel = FamilyAccessLevel.Viewer,
            SharedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var handler = new GlobalFamilySearchQueryHandler(
            unitOfWork,
            new TestCurrentUserService(viewerId),
            new FamilyAccessService(context));
        var results = await handler.Handle(new GlobalFamilySearchQuery(), CancellationToken.None);

        results.Should().BeEmpty();
    }

    [Fact]
    public async Task DashboardMetrics_ShouldOnlyCountPeopleVisibleToCurrentUser()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var ownerId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var family = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = "Private family",
            FamilyCode = Guid.NewGuid().ToString("N"),
            OwnerId = ownerId,
            IsPrivate = true
        };
        var visiblePerson = NewPerson("Visible");
        visiblePerson.FamilyId = family.Id;
        visiblePerson.Visibility = PersonVisibility.FamilyOnly;
        var restrictedPerson = NewPerson("Restricted");
        restrictedPerson.FamilyId = family.Id;
        restrictedPerson.Visibility = PersonVisibility.Restricted;
        context.Families.Add(family);
        context.Persons.AddRange(visiblePerson, restrictedPerson);
        context.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = viewerId,
            AccessLevel = FamilyAccessLevel.Viewer,
            SharedDate = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var handler = new GetDashboardMetricsQueryHandler(
            unitOfWork,
            new TestCurrentUserService(viewerId),
            new FamilyAccessService(context));
        var metrics = await handler.Handle(new GetDashboardMetricsQuery(), CancellationToken.None);

        metrics.Families.Should().Be(1);
        metrics.TotalFamilyMembers.Should().Be(1);
    }

    [Fact]
    public async Task ShareFamily_ShouldRestoreExistingDeletedShare()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var family = new Family { Id = Guid.NewGuid(), FamilyName = "Family", FamilyCode = "FAM-RESTORE" };
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.test",
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User",
            IsActive = true
        };
        var revokedShare = new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = user.Id,
            AccessLevel = FamilyAccessLevel.Viewer,
            IsDeleted = true
        };
        context.Families.Add(family);
        context.Users.Add(user);
        context.FamilySharings.Add(revokedShare);
        await context.SaveChangesAsync();

        var handler = new ShareFamilyCommandHandler(
            unitOfWork,
            new AutoMapper.Mapper(new AutoMapper.MapperConfiguration(cfg =>
                cfg.AddProfile<FamilyTree.Application.Mappings.MappingProfile>())));

        var result = await handler.Handle(new ShareFamilyCommand
        {
            FamilyId = family.Id,
            SharedWithUserId = user.Id,
            AccessLevel = FamilyAccessLevel.Editor
        }, CancellationToken.None);

        result.AccessLevel.Should().Be(FamilyAccessLevel.Editor);
        context.FamilySharings.IgnoreQueryFilters().Should().ContainSingle()
            .Which.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task NotificationCommands_ShouldNotChangeAnotherUsersNotification()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var owner = new User
        {
            Id = Guid.NewGuid(),
            Email = "owner@example.test",
            PasswordHash = "hash",
            FirstName = "Owner",
            LastName = "User",
            IsActive = true
        };
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = owner.Id,
            NotificationType = NotificationType.Birthday,
            Title = "Birthday",
            Message = "A birthday",
            NotificationDate = DateTime.UtcNow
        };
        context.Users.Add(owner);
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();

        var currentUser = new TestCurrentUserService(Guid.NewGuid());
        var markHandler = new MarkNotificationAsReadCommandHandler(unitOfWork, currentUser);
        var deleteHandler = new DeleteNotificationCommandHandler(unitOfWork, currentUser);

        var mark = () => markHandler.Handle(
            new MarkNotificationAsReadCommand { NotificationId = notification.Id },
            CancellationToken.None);
        var delete = () => deleteHandler.Handle(
            new DeleteNotificationCommand { NotificationId = notification.Id },
            CancellationToken.None);

        await mark.Should().ThrowAsync<KeyNotFoundException>();
        await delete.Should().ThrowAsync<KeyNotFoundException>();
        notification.IsRead.Should().BeFalse();
        notification.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task BirthdayJob_ShouldUseFamilyDateAndSendOnlyOncePerLocalDate()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        var owner = NewUser("owner");
        var sharedUser = NewUser("shared");
        var unrelatedUser = NewUser("unrelated");
        var family = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = "Private family",
            FamilyCode = "PRIVATE-1",
            OwnerId = owner.Id,
            IsPrivate = true,
            TimeZoneId = "America/Los_Angeles"
        };
        var birthdayPerson = new Person
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            FirstName = "Person",
            LastName = "Birthday",
            Gender = Gender.Other,
            IsAlive = true,
            DateOfBirth = new DateTime(1996, 2, 29),
            Visibility = PersonVisibility.FamilyOnly
        };
        context.Users.AddRange(owner, sharedUser, unrelatedUser);
        context.Families.Add(family);
        context.Persons.Add(birthdayPerson);
        context.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = sharedUser.Id,
            AccessLevel = FamilyAccessLevel.Viewer,
            ExpiryDate = new DateTime(2026, 2, 27, 0, 0, 0, DateTimeKind.Utc)
        });
        await context.SaveChangesAsync();

        var service = new CollectingNotificationService();
        var job = new FamilyBackgroundJobs(
            context,
            NullLogger<FamilyBackgroundJobs>.Instance,
            new[] { service },
            new FixedTimeProvider(new DateTimeOffset(2026, 3, 1, 7, 30, 0, TimeSpan.Zero)));

        await job.SendBirthdayNotifications();
        await job.SendBirthdayNotifications();

        service.Messages.Select(message => message.UserId)
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(owner.Id);
        var storedNotification = await context.Notifications.SingleAsync();
        storedNotification.OccurrenceDate.Should().Be(new DateOnly(2026, 2, 28));
    }

    [Fact]
    public async Task FamilyAccessService_ShouldHonorOwnerShareExpiryAndFamilyPrivacy()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        var ownerId = Guid.NewGuid();
        var sharedUserId = Guid.NewGuid();
        var expiredUserId = Guid.NewGuid();
        var privateFamily = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = "Private",
            FamilyCode = "PRIVATE-2",
            OwnerId = ownerId,
            IsPrivate = true
        };
        context.Families.Add(privateFamily);
        context.FamilySharings.AddRange(
            new FamilySharing
            {
                Id = Guid.NewGuid(),
                FamilyId = privateFamily.Id,
                SharedWithUserId = sharedUserId,
                AccessLevel = FamilyAccessLevel.Editor,
                ExpiryDate = DateTime.UtcNow.AddDays(1)
            },
            new FamilySharing
            {
                Id = Guid.NewGuid(),
                FamilyId = privateFamily.Id,
                SharedWithUserId = expiredUserId,
                AccessLevel = FamilyAccessLevel.Viewer,
                ExpiryDate = DateTime.UtcNow.AddDays(-1)
            });
        await context.SaveChangesAsync();

        var service = new FamilyAccessService(context);

        (await service.GetAccessLevelAsync(privateFamily.Id, ownerId)).Should().Be(FamilyAccessLevel.FamilyOwner);
        (await service.GetAccessLevelAsync(privateFamily.Id, sharedUserId)).Should().Be(FamilyAccessLevel.Editor);
        (await service.GetAccessLevelAsync(privateFamily.Id, expiredUserId)).Should().BeNull();
        (await service.GetAccessLevelAsync(privateFamily.Id, Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task CreateFamily_ShouldGrantCreatorFamilyOwnerAccess()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var ownerId = Guid.NewGuid();
        var handler = new CreateFamilyCommandHandler(
            unitOfWork,
            new AutoMapper.Mapper(new AutoMapper.MapperConfiguration(cfg =>
                cfg.AddProfile<FamilyTree.Application.Mappings.MappingProfile>())),
            new TestCurrentUserService(ownerId));

        var result = await handler.Handle(
            new CreateFamilyCommand { FamilyName = "Owner family" },
            CancellationToken.None);

        var family = await context.Families.SingleAsync(item => item.Id == result.Id);
        var ownerShare = await context.FamilySharings.SingleAsync(share => share.FamilyId == result.Id);
        family.OwnerId.Should().Be(ownerId);
        ownerShare.SharedWithUserId.Should().Be(ownerId);
        ownerShare.AccessLevel.Should().Be(FamilyAccessLevel.FamilyOwner);
    }

    private static Person NewPerson(string firstName) => new()
    {
        Id = Guid.NewGuid(),
        FamilyId = Guid.NewGuid(),
        FirstName = firstName,
        LastName = "Test",
        Gender = Gender.Other,
        IsAlive = true
    };

    private static Relationship ParentLink(Person child, Person parent) => new()
    {
        Id = Guid.NewGuid(),
        PersonId = parent.Id,
        RelatedPersonId = child.Id,
        RelationshipType = RelationshipType.Parent,
        Category = RelationshipCategory.ParentChild,
        Subtype = RelationshipSubtype.Biological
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

    private sealed class CollectingNotificationService : INotificationService
    {
        public string Channel => "test";
        public List<NotificationMessage> Messages { get; } = new();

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

    private sealed class TestCurrentUserService(Guid userId) : ICurrentUserService
    {
        public string UserId => userId.ToString();
        public string Email => "test@example.test";
    }
}
