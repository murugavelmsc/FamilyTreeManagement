using System.Text.Json;
using AutoMapper;
using FamilyTree.Application.Handlers.Queries;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Mappings;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Xunit;

namespace FamilyTree.Tests;

public class QueryHandlersCoverageTests
{
    private sealed class ThrowingFamilyCacheService : IFamilyCacheService
    {
        public Task<string?> GetTreeAsync(Guid familyId, Guid? rootPersonId = null, string direction = "both", int depth = 0, CancellationToken cancellationToken = default, string? cacheScope = null)
            => throw new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis is unavailable");

        public Task SetTreeAsync(Guid familyId, string value, Guid? rootPersonId = null, string direction = "both", int depth = 0, CancellationToken cancellationToken = default, string? cacheScope = null)
            => throw new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis is unavailable");

        public Task InvalidateFamilyAsync(Guid familyId, CancellationToken cancellationToken = default)
            => throw new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis is unavailable");
    }

    [Fact]
    public async Task GetFamilyTree_WhenCacheThrows_ShouldFallbackToDatabase()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);

        var familyId = Guid.NewGuid();
        var family = new Family { Id = familyId, FamilyName = "FamCacheFallback" };
        var father = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Root", LastName = "User", Gender = Gender.Male, IsAlive = true };
        var child = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Child", LastName = "User", Gender = Gender.Female, IsAlive = true };

        context.Families.Add(family);
        context.Persons.AddRange(father, child);
        context.Relationships.Add(new Relationship
        {
            Id = Guid.NewGuid(),
            PersonId = father.Id,
            RelatedPersonId = child.Id,
            RelationshipType = RelationshipType.Parent,
            Category = RelationshipCategory.ParentChild,
            Subtype = RelationshipSubtype.Biological
        });
        await context.SaveChangesAsync();

        var service = new FamilyTreeQueryService(unitOfWork, new ThrowingFamilyCacheService());
        var result = await service.GetTreeAsync(familyId, CancellationToken.None);

        result.Should().NotBeNull();
        var json = JsonSerializer.Serialize(result);
        json.Should().Contain("familyId");
        json.Should().Contain("nodes");
    }

    [Fact]
    public async Task QueryHandlers_ShouldReturnFilteredGraphAndHierarchyData()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));

        var familyId = Guid.NewGuid();
        var family = new Family { Id = familyId, FamilyName = "Fam1" };
        var p1 = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "A", LastName = "Z", Gender = Gender.Male, IsAlive = true };
        var p2 = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "B", LastName = "Z", Gender = Gender.Female, IsAlive = true };
        var p3 = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "C", LastName = "Z", Gender = Gender.Female, IsAlive = true };

        context.Families.Add(family);
        context.Persons.AddRange(p1, p2, p3);
        context.Relationships.AddRange(
            new Relationship { Id = Guid.NewGuid(), PersonId = p1.Id, RelatedPersonId = p2.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new Relationship { Id = Guid.NewGuid(), PersonId = p2.Id, RelatedPersonId = p3.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new Relationship { Id = Guid.NewGuid(), PersonId = p2.Id.CompareTo(p3.Id) < 0 ? p2.Id : p3.Id, RelatedPersonId = p2.Id.CompareTo(p3.Id) < 0 ? p3.Id : p2.Id, RelationshipType = RelationshipType.Sibling, Category = RelationshipCategory.Sibling, Subtype = RelationshipSubtype.UnknownSibling });
        context.Documents.Add(new Document { Id = Guid.NewGuid(), PersonId = p1.Id, DocumentName = "Doc", DocumentType = "pdf", FilePath = "path", UploadedDate = DateTime.UtcNow });
        context.Addresses.Add(new Address { Id = Guid.NewGuid(), PersonId = p1.Id, AddressLine1 = "A1", City = "City", State = "State", Country = "Country", PostalCode = "1000" });
        await context.SaveChangesAsync();

        var families = new GetAllFamiliesQueryHandler(unitOfWork, mapper);
        (await families.Handle(new GetAllFamiliesQuery { Search = "Fam" }, CancellationToken.None)).Should().NotBeEmpty();

        var persons = new GetAllPersonsQueryHandler(unitOfWork, mapper);
        (await persons.Handle(new GetAllPersonsQuery { FamilyId = familyId, Search = "A" }, CancellationToken.None)).Should().NotBeEmpty();

        var tree = new GetFamilyTreeQueryHandler(unitOfWork);
        var treeResult = await tree.Handle(new GetFamilyTreeQuery { FamilyId = familyId }, CancellationToken.None);
        treeResult.Should().NotBeNull();

        var hierarchy = new GetFamilyHierarchyQueryHandler(unitOfWork);
        var hierarchyResult = await hierarchy.Handle(new GetFamilyHierarchyQuery { FamilyId = familyId }, CancellationToken.None);
        hierarchyResult.Should().NotBeNull();

        var ancestors = new GetAncestorsQueryHandler(unitOfWork, mapper);
        (await ancestors.Handle(new GetAncestorsQuery { PersonId = p3.Id }, CancellationToken.None)).Should().NotBeEmpty();

        var descendants = new GetDescendantsQueryHandler(unitOfWork, mapper);
        (await descendants.Handle(new GetDescendantsQuery { PersonId = p1.Id }, CancellationToken.None)).Should().NotBeEmpty();

        var siblings = new GetSiblingsQueryHandler(unitOfWork, mapper);
        await siblings.Handle(new GetSiblingsQuery { PersonId = p2.Id }, CancellationToken.None);

        var cousins = new GetCousinQueryHandler(unitOfWork, mapper);
        await cousins.Handle(new GetCousinQuery { PersonId = p2.Id }, CancellationToken.None);

        var docsByPerson = new GetDocumentsByPersonQueryHandler(unitOfWork, mapper);
        (await docsByPerson.Handle(new GetDocumentsByPersonQuery { PersonId = p1.Id }, CancellationToken.None)).Should().ContainSingle();

        var docsById = new GetDocumentByIdQueryHandler(unitOfWork, mapper);
        var anyDoc = context.Documents.First();
        (await docsById.Handle(new GetDocumentByIdQuery { Id = anyDoc.Id }, CancellationToken.None)).Should().NotBeNull();

        var allDocs = new GetAllDocumentsQueryHandler(unitOfWork, mapper);
        (await allDocs.Handle(new GetAllDocumentsQuery { PersonId = p1.Id }, CancellationToken.None)).Should().NotBeEmpty();

        var addresses = new GetAddressesByPersonQueryHandler(unitOfWork, mapper);
        (await addresses.Handle(new GetAddressesByPersonQuery { PersonId = p1.Id }, CancellationToken.None)).Should().NotBeEmpty();
    }
}
