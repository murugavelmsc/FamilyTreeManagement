using AutoMapper;
using FamilyTree.Application.DTOs;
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

public class RelationshipQueryTests
{
    [Fact]
    public async Task GetSiblings_ShouldReturnSiblings()
    {
        var people = new List<Person>
        {
            new() { Id = Guid.NewGuid(), FirstName = "A", LastName = "One" },
            new() { Id = Guid.NewGuid(), FirstName = "B", LastName = "One" },
            new() { Id = Guid.NewGuid(), FirstName = "Parent", LastName = "One" }
        };

        var relationships = new List<Relationship>
        {
            new() { Id = Guid.NewGuid(), PersonId = people[2].Id, RelatedPersonId = people[0].Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new() { Id = Guid.NewGuid(), PersonId = people[2].Id, RelatedPersonId = people[1].Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological }
        };

        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        context.Persons.AddRange(people);
        context.Relationships.AddRange(relationships);
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork(context);

        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));
        var handler = new GetSiblingsQueryHandler(uow, mapper);

        var result = await handler.Handle(new GetSiblingsQuery { PersonId = people[0].Id }, CancellationToken.None);

        result.Should().ContainSingle();
        result.First().FirstName.Should().Be("B");
    }

    [Fact]
    public async Task GlobalFamilySearch_ShouldMatchBirthAndSpouseFamilyMembers()
    {
        var currentFamily = Guid.NewGuid();
        var birthFamily = Guid.NewGuid();
        var spouseFamily = Guid.NewGuid();

        var familyA = new Family { Id = currentFamily, FamilyName = "Current Family", FamilyCode = "CF-1", OwnerId = Guid.NewGuid() };
        var familyB = new Family { Id = birthFamily, FamilyName = "Birth Family", FamilyCode = "BF-1", OwnerId = Guid.NewGuid() };
        var familyC = new Family { Id = spouseFamily, FamilyName = "Spouse Family", FamilyCode = "SF-1", OwnerId = Guid.NewGuid() };

        var person = new Person
        {
            Id = Guid.NewGuid(),
            FamilyId = currentFamily,
            BirthFamilyId = birthFamily,
            OriginalFamilyId = birthFamily,
            FirstName = "Asha",
            LastName = "Reddy"
        };

        var spouse = new Person
        {
            Id = Guid.NewGuid(),
            FamilyId = spouseFamily,
            BirthFamilyId = spouseFamily,
            OriginalFamilyId = spouseFamily,
            FirstName = "Ravi",
            LastName = "Reddy"
        };

        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        context.Families.AddRange(familyA, familyB, familyC);
        context.Persons.AddRange(person, spouse);
        context.Marriages.Add(new Marriage
        {
            FamilyId = spouseFamily,
            Person1Id = person.Id,
            Person2Id = spouse.Id,
            MarriageDate = DateTime.UtcNow.AddYears(-3),
            MarriageType = MarriageType.Civil,
            IsDeleted = false
        });
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork(context);
        var handler = new GlobalFamilySearchQueryHandler(uow);

        var birthMatch = await handler.Handle(new GlobalFamilySearchQuery { FamilyId = birthFamily, SearchTerm = "" }, CancellationToken.None);
        var spouseMatch = await handler.Handle(new GlobalFamilySearchQuery { FamilyId = spouseFamily, SearchTerm = "" }, CancellationToken.None);

        birthMatch.Should().Contain(x => x.PersonId == person.Id);
        spouseMatch.Should().Contain(x => x.PersonId == person.Id);
    }

    [Fact]
    public async Task GetRelationshipsForPerson_ShouldFilterDuplicateAndSelfRelationships()
    {
        var person = new Person
        {
            Id = Guid.NewGuid(),
            FirstName = "Jayalakshmi",
            LastName = "Natesan"
        };

        var mother = new Person
        {
            Id = Guid.NewGuid(),
            FirstName = "Sethu",
            LastName = "Ammal"
        };

        var relationships = new List<Relationship>
        {
            new() { Id = Guid.NewGuid(), PersonId = mother.Id, RelatedPersonId = person.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new() { Id = Guid.NewGuid(), PersonId = person.Id, RelatedPersonId = person.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological },
            new() { Id = Guid.NewGuid(), PersonId = mother.Id, RelatedPersonId = person.Id, RelationshipType = RelationshipType.Parent, Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological }
        };

        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        context.Persons.AddRange(person, mother);
        context.Relationships.AddRange(relationships);
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));
        var handler = new GetRelationshipsForPersonQueryHandler(uow, mapper);

        var result = (await handler.Handle(new GetRelationshipsForPersonQuery { PersonId = person.Id }, CancellationToken.None)).ToList();

        result.Should().ContainSingle(r => r.PersonId == mother.Id &&
                                           r.RelatedPersonId == person.Id &&
                                           r.Category == RelationshipCategory.ParentChild);
        result.Should().NotContain(r => r.PersonId == r.RelatedPersonId);
    }

    [Fact]
    public void Person_ShouldKeepBirthFamilySeparateFromMarriageFamily()
    {
        var person = new Person
        {
            Id = Guid.NewGuid(),
            FamilyId = Guid.NewGuid(),
            BirthFamilyId = Guid.NewGuid(),
            OriginalFamilyId = Guid.NewGuid()
        };

        person.LineageFamilyId.Should().Be(person.OriginalFamilyId);
        person.BirthFamilyId.Should().NotBe(person.FamilyId);

        var membership = new PersonFamilyMembership
        {
            PersonId = person.Id,
            FamilyId = Guid.NewGuid(),
            MembershipType = MembershipType.Marriage
        };

        membership.MembershipType.Should().Be(MembershipType.Marriage);

        var name = new PersonName
        {
            PersonId = person.Id,
            NameType = NameType.MarriedName,
            FirstName = "Kamatchi",
            LastName = "Sadagopan"
        };

        name.NameType.Should().Be(NameType.MarriedName);
        name.FirstName.Should().Be("Kamatchi");
    }
}
