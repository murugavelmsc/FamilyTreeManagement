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

public class DescendantGenerationTests
{
    [Fact]
    public async Task Descendants_ShouldBeGroupedByGenerationAndRespectDepth()
    {
        var familyId = Guid.NewGuid();
        var ancestor = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Ancestor", LastName = "Root" };
        var child = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Child", LastName = "Root" };
        var grandchild = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Grandchild", LastName = "Root" };

        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        context.Persons.AddRange(ancestor, child, grandchild);
        context.Relationships.AddRange(
            new Relationship { Id = Guid.NewGuid(), PersonId = ancestor.Id, RelatedPersonId = child.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new Relationship { Id = Guid.NewGuid(), PersonId = child.Id, RelatedPersonId = grandchild.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological });
        await context.SaveChangesAsync();

        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(configuration => configuration.AddProfile<MappingProfile>()));
        var handler = new GetDescendantGenerationsQueryHandler(unitOfWork, mapper);

        var result = (await handler.Handle(new GetDescendantGenerationsQuery { PersonId = ancestor.Id, MaxGenerations = 1 }, CancellationToken.None)).ToList();

        result.Should().ContainSingle();
        result[0].Generation.Should().Be(1);
        result[0].Persons.Should().ContainSingle(descendant => descendant.Id == child.Id);
    }
}
