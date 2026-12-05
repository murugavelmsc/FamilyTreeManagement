using AutoMapper;
using FamilyTree.Application.Handlers.Queries;
using FamilyTree.Application.Mappings;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FamilyTree.Tests;

public class RelationshipGraphEdgeCaseTests
{
    [Fact]
    public async Task Ancestors_ShouldHandleCycle_WithoutInfiniteLoop()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));

        var a = new Person { Id = Guid.NewGuid(), FamilyId = Guid.NewGuid(), FirstName = "A", LastName = "N", IsAlive = true };
        var b = new Person { Id = Guid.NewGuid(), FamilyId = a.FamilyId, FirstName = "B", LastName = "N", IsAlive = true };
        context.Persons.AddRange(a, b);
        context.Relationships.AddRange(
            new Relationship { Id = Guid.NewGuid(), PersonId = a.Id, RelatedPersonId = b.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new Relationship { Id = Guid.NewGuid(), PersonId = b.Id, RelatedPersonId = a.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological });
        await context.SaveChangesAsync();

        var handler = new GetAncestorsQueryHandler(unitOfWork, mapper);
        var result = (await handler.Handle(new GetAncestorsQuery { PersonId = a.Id }, CancellationToken.None)).ToList();

        result.Should().ContainSingle(x => x.Id == b.Id);
    }

    [Fact]
    public async Task Descendants_ShouldReturnTransitiveChildren()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));

        var grandParent = new Person { Id = Guid.NewGuid(), FamilyId = Guid.NewGuid(), FirstName = "G", LastName = "P", IsAlive = true };
        var parent = new Person { Id = Guid.NewGuid(), FamilyId = grandParent.FamilyId, FirstName = "P", LastName = "C", IsAlive = true };
        var child = new Person { Id = Guid.NewGuid(), FamilyId = grandParent.FamilyId, FirstName = "C", LastName = "C", IsAlive = true };

        context.Persons.AddRange(grandParent, parent, child);
        context.Relationships.AddRange(
            new Relationship { Id = Guid.NewGuid(), PersonId = grandParent.Id, RelatedPersonId = parent.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new Relationship { Id = Guid.NewGuid(), PersonId = parent.Id, RelatedPersonId = child.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological });

        await context.SaveChangesAsync();

        var handler = new GetDescendantsQueryHandler(unitOfWork, mapper);
        var result = (await handler.Handle(new GetDescendantsQuery { PersonId = grandParent.Id }, CancellationToken.None)).ToList();

        result.Select(x => x.Id).Should().Contain(parent.Id).And.Contain(child.Id);
    }
}
