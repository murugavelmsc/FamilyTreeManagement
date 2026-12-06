using FamilyTree.Application.Rules;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using Xunit;

namespace FamilyTree.Tests;

public class RelationshipPathFinderTests
{
    private static Person Person(string name, Gender gender = Gender.Unknown) => new()
    {
        Id = Guid.NewGuid(),
        FirstName = name,
        LastName = "Test",
        Gender = gender
    };

    [Fact]
    public void Find_ShouldReturnDirectParentRelationship()
    {
        var parent = Person("Alex", Gender.Male);
        var child = Person("Jordan", Gender.Female);
        var relationship = new PersonRelationship
        {
            Id = Guid.NewGuid(),
            PersonId = parent.Id,
            RelatedPersonId = child.Id,
            Category = RelationshipCategory.ParentChild,
            Subtype = RelationshipSubtype.Biological
        };

        var result = RelationshipPathFinder.Find(parent.Id, child.Id,
            [parent, child], [relationship], []);

        Assert.True(result.Found);
        Assert.Equal("Daughter", result.RelationshipLabel);
        Assert.Equal(1, result.Degrees);
        Assert.Equal(2, result.Path.Count);
        Assert.Equal("Daughter", result.Path[0].RelationshipToNext);
    }

    [Fact]
    public void Find_ShouldReturnFirstCousinThroughParentSiblingLink()
    {
        var parentA = Person("Parent A", Gender.Female);
        var parentB = Person("Parent B", Gender.Male);
        var cousinParent = Person("Aunt", Gender.Female);
        var personA = Person("Person A", Gender.Male);
        var personB = Person("Person B", Gender.Female);
        var people = new[] { parentA, parentB, cousinParent, personA, personB };
        var relationships = new[]
        {
            new PersonRelationship
            {
                Id = Guid.NewGuid(), PersonId = parentA.Id, RelatedPersonId = personA.Id,
                Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological
            },
            new PersonRelationship
            {
                Id = Guid.NewGuid(), PersonId = cousinParent.Id, RelatedPersonId = personB.Id,
                Category = RelationshipCategory.ParentChild, Subtype = RelationshipSubtype.Biological
            },
            new PersonRelationship
            {
                Id = Guid.NewGuid(), PersonId = parentA.Id, RelatedPersonId = cousinParent.Id,
                Category = RelationshipCategory.Sibling, Subtype = RelationshipSubtype.FullSibling
            }
        };

        var result = RelationshipPathFinder.Find(personA.Id, personB.Id, people, relationships, []);

        Assert.True(result.Found);
        Assert.Equal("First Cousin", result.RelationshipLabel);
        Assert.Equal(3, result.Degrees);
        Assert.Equal(4, result.Path.Count);
    }

    [Fact]
    public void Find_ShouldReturnSpouseFromMarriageRecord()
    {
        var person = Person("Taylor", Gender.Female);
        var spouse = Person("Morgan", Gender.Male);
        var marriage = new Marriage
        {
            Id = Guid.NewGuid(),
            Person1Id = person.Id,
            Person2Id = spouse.Id
        };

        var result = RelationshipPathFinder.Find(person.Id, spouse.Id, [person, spouse], [], [marriage]);

        Assert.True(result.Found);
        Assert.Equal("Husband", result.RelationshipLabel);
        Assert.Equal("Husband", result.Path[0].RelationshipToNext);
    }

    [Fact]
    public void Find_ShouldReportNoRecordedConnectionInsteadOfInventingAPath()
    {
        var person = Person("Taylor");
        var other = Person("Morgan");

        var result = RelationshipPathFinder.Find(person.Id, other.Id, [person, other], [], []);

        Assert.False(result.Found);
        Assert.Equal("No recorded connection", result.RelationshipLabel);
        Assert.Empty(result.Path);
    }

    [Fact]
    public void Find_ShouldReturnSamePersonWithoutTraversingGraph()
    {
        var person = Person("Taylor");

        var result = RelationshipPathFinder.Find(person.Id, person.Id, [person], [], []);

        Assert.True(result.Found);
        Assert.Equal(0, result.Degrees);
        Assert.Equal("Self", result.RelationshipLabel);
        Assert.Single(result.Path);
    }
}
