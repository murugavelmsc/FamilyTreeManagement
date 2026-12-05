using FamilyTree.Application.Commands;
using FamilyTree.Application.Validators;
using FluentAssertions;
using Xunit;

namespace FamilyTree.Tests;

public class CommandValidatorTests
{
    [Fact]
    public void CreateFamilyValidator_ShouldFail_WhenFamilyNameIsMissing()
    {
        var validator = new CreateFamilyCommandValidator();
        var command = new CreateFamilyCommand { FamilyName = string.Empty };

        var result = validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreatePersonValidator_ShouldPass_WhenValid()
    {
        var validator = new CreatePersonCommandValidator();
        var command = new CreatePersonCommand
        {
            FamilyId = Guid.NewGuid(),
            FirstName = "John",
            LastName = "Doe",
            IsAlive = true
        };

        var result = validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreatePersonValidator_ShouldFail_WhenDeathPrecedesBirth()
    {
        var validator = new CreatePersonCommandValidator();
        var command = new CreatePersonCommand
        {
            FamilyId = Guid.NewGuid(),
            FirstName = "John",
            LastName = "Doe",
            DateOfBirth = new DateTime(1990, 1, 1),
            DateOfDeath = new DateTime(1989, 1, 1)
        };

        validator.Validate(command).IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreateRelationshipValidator_ShouldFail_WhenRelationshipTargetsTheSamePerson()
    {
        var validator = new CreateRelationshipCommandValidator();
        var personId = Guid.NewGuid();
        var command = new CreateRelationshipCommand { PersonId = personId, RelatedPersonId = personId };

        validator.Validate(command).IsValid.Should().BeFalse();
    }
}
