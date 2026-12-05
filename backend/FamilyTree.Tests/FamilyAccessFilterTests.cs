using FamilyTree.API.Services;
using FamilyTree.Application.DTOs;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace FamilyTree.Tests;

public class FamilyAccessFilterTests
{
    [Fact]
    public async Task PersonEndpoint_ShouldHideFamilyWhenShareIsExpired()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new FamilyTreeDbContext(options);
        var userId = Guid.NewGuid();
        var family = NewFamily();
        var person = NewPerson(family.Id);
        dbContext.Families.Add(family);
        dbContext.Persons.Add(person);
        dbContext.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = userId,
            AccessLevel = FamilyAccessLevel.Viewer,
            ExpiryDate = DateTime.UtcNow.AddMinutes(-1)
        });
        await dbContext.SaveChangesAsync();

        var filter = new FamilyAccessFilter(dbContext, new FamilyAccessService(dbContext));
        var (actionContext, executingContext) = CreateActionContext(userId, person.Id);
        var nextCalled = false;

        await filter.OnActionExecutionAsync(executingContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
        });

        nextCalled.Should().BeFalse();
        executingContext.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task PersonEndpoint_ShouldHideRestrictedPersonFromViewer()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new FamilyTreeDbContext(options);
        var userId = Guid.NewGuid();
        var family = NewFamily();
        var person = NewPerson(family.Id);
        person.Visibility = PersonVisibility.Restricted;
        dbContext.Families.Add(family);
        dbContext.Persons.Add(person);
        dbContext.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = userId,
            AccessLevel = FamilyAccessLevel.Viewer,
            ExpiryDate = DateTime.UtcNow.AddDays(1)
        });
        await dbContext.SaveChangesAsync();

        var filter = new FamilyAccessFilter(dbContext, new FamilyAccessService(dbContext));
        var (actionContext, executingContext) = CreateActionContext(userId, person.Id);
        var nextCalled = false;

        await filter.OnActionExecutionAsync(executingContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
        });

        nextCalled.Should().BeFalse();
        executingContext.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DocumentEndpoint_ShouldHideEditorsOnlyDocumentFromViewer()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new FamilyTreeDbContext(options);
        var userId = Guid.NewGuid();
        var family = NewFamily();
        var person = NewPerson(family.Id);
        var document = new Document
        {
            Id = Guid.NewGuid(),
            PersonId = person.Id,
            DocumentName = "Private record",
            DocumentType = "PDF",
            FilePath = "private.pdf",
            DocumentGroupId = Guid.NewGuid(),
            AccessLevel = DocumentAccessLevel.EditorsOnly
        };
        dbContext.Families.Add(family);
        dbContext.Persons.Add(person);
        dbContext.Documents.Add(document);
        dbContext.FamilySharings.Add(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = userId,
            AccessLevel = FamilyAccessLevel.Viewer,
            ExpiryDate = DateTime.UtcNow.AddDays(1)
        });
        await dbContext.SaveChangesAsync();

        var filter = new FamilyAccessFilter(dbContext, new FamilyAccessService(dbContext));
        var (actionContext, executingContext) = CreateActionContext(
            userId,
            document.Id,
            "Documents",
            "GetDocument",
            "id");
        var nextCalled = false;

        await filter.OnActionExecutionAsync(executingContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
        });

        nextCalled.Should().BeFalse();
        executingContext.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task PersonEndpoint_ShouldAllowFamilyOwnerToViewPrivatePerson()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new FamilyTreeDbContext(options);
        var userId = Guid.NewGuid();
        var family = NewFamily();
        family.OwnerId = userId;
        var person = NewPerson(family.Id);
        person.Visibility = PersonVisibility.Private;
        dbContext.Families.Add(family);
        dbContext.Persons.Add(person);
        await dbContext.SaveChangesAsync();

        var filter = new FamilyAccessFilter(dbContext, new FamilyAccessService(dbContext));
        var (actionContext, executingContext) = CreateActionContext(userId, person.Id);
        var nextCalled = false;

        await filter.OnActionExecutionAsync(executingContext, () =>
        {
            nextCalled = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, new List<IFilterMetadata>(), new object()));
        });

        nextCalled.Should().BeTrue();
    }

    private static (ActionContext Action, ActionExecutingContext Executing) CreateActionContext(
        Guid userId,
        Guid resourceId,
        string controller = "Persons",
        string action = "GetPerson",
        string argumentName = "personId")
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) },
                "test"))
        };
        httpContext.Request.Method = HttpMethods.Get;

        var routeData = new RouteData();
        routeData.Values["controller"] = controller;
        routeData.Values["action"] = action;
        routeData.Values[argumentName] = resourceId.ToString();

        var actionContext = new ActionContext(
            httpContext,
            routeData,
            new ActionDescriptor
            {
                RouteValues = new Dictionary<string, string?>
                {
                    ["controller"] = controller,
                    ["action"] = action
                }
            },
            new ModelStateDictionary());
        var executingContext = new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?> { [argumentName] = resourceId },
            new object());
        return (actionContext, executingContext);
    }

    private static Family NewFamily() => new()
    {
        Id = Guid.NewGuid(),
        FamilyName = "Private",
        FamilyCode = Guid.NewGuid().ToString("N"),
        OwnerId = Guid.NewGuid(),
        IsPrivate = true
    };

    private static Person NewPerson(Guid familyId) => new()
    {
        Id = Guid.NewGuid(),
        FamilyId = familyId,
        FirstName = "Test",
        LastName = "Person",
        Gender = Gender.Other,
        IsAlive = true
    };
}
