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

public class AncestorGenerationTests
{
    [Fact]
    public async Task Ancestors_ShouldBeGroupedByGeneration()
    {
        var familyId = Guid.NewGuid();
        var person = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "David", LastName = "Root" };
        var parent = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Father", LastName = "Root" };
        var grandparent = new Person { Id = Guid.NewGuid(), FamilyId = familyId, FirstName = "Grandfather", LastName = "Root" };

        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        context.Persons.AddRange(person, parent, grandparent);
        context.Relationships.AddRange(
            new Relationship { Id = Guid.NewGuid(), PersonId = parent.Id, RelatedPersonId = person.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new Relationship { Id = Guid.NewGuid(), PersonId = grandparent.Id, RelatedPersonId = parent.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological });
        await context.SaveChangesAsync();

        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(configuration => configuration.AddProfile<MappingProfile>()));
        var handler = new GetAncestorGenerationsQueryHandler(unitOfWork, mapper);

        var result = (await handler.Handle(new GetAncestorGenerationsQuery { PersonId = person.Id, MaxGenerations = 3 }, CancellationToken.None)).ToList();

        result.Should().HaveCount(2);
        result[0].Generation.Should().Be(1);
        result[0].Persons.Should().ContainSingle(ancestor => ancestor.Id == parent.Id);
        result[1].Generation.Should().Be(2);
        result[1].Persons.Should().ContainSingle(ancestor => ancestor.Id == grandparent.Id);
    }
}
