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

    [Theory]
    [InlineData("Short1", false)]
    [InlineData("elevenchars", false)]
    [InlineData("twelve-chars", true)]
    [InlineData("a long passphrase without digits", true)]
    [InlineData("password12345", false)]
    [InlineData("aaaaaaaaaaaaaaaa", false)]
    public void RegisterUserValidator_ShouldApplyPasswordPolicy(string password, bool expectedValid)
    {
        var validator = new RegisterUserCommandValidator();
        var command = new RegisterUserCommand
        {
            Email = "person@example.com",
            Password = password,
            FirstName = "Test",
            LastName = "User"
        };

        validator.Validate(command).IsValid.Should().Be(expectedValid);
    }

    [Fact]
    public void RegisterUserValidator_ShouldRejectPasswordLongerThan72Bytes()
    {
        var validator = new RegisterUserCommandValidator();
        var command = new RegisterUserCommand
        {
            Email = "person@example.com",
            Password = new string('x', 36) + new string('y', 37),
            FirstName = "Test",
            LastName = "User"
        };

        validator.Validate(command).IsValid.Should().BeFalse();
    }

    [Fact]
    public void RegisterUserValidator_ShouldRejectPasswordEqualToEmail()
    {
        var validator = new RegisterUserCommandValidator();
        var command = new RegisterUserCommand
        {
            Email = "someone.long@example.com",
            Password = "someone.long@example.com",
            FirstName = "Test",
            LastName = "User"
        };

        validator.Validate(command).IsValid.Should().BeFalse();
    }
}
