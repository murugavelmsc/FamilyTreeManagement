using System.Text;
using FluentValidation;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Rules;
using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.Validators;

public class CreateFamilyCommandValidator : AbstractValidator<CreateFamilyCommand>
{
    public CreateFamilyCommandValidator()
    {
        RuleFor(x => x.FamilyName)
            .NotEmpty().WithMessage("Family name is required")
            .MaximumLength(150).WithMessage("Family name must not exceed 150 characters");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters");

        RuleFor(x => x.FamilyCode)
            .MaximumLength(30).WithMessage("Family code must not exceed 30 characters")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("Family code may contain only letters, numbers, and hyphens")
            .When(x => !string.IsNullOrWhiteSpace(x.FamilyCode));

        RuleFor(x => x.Origin).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(100);
        RuleFor(x => x.Region).MaximumLength(100);
        RuleFor(x => x.TimeZoneId)
            .NotEmpty()
            .MaximumLength(100)
            .Must(FamilyTimeZoneRules.IsValid)
            .WithMessage("A valid time zone ID is required.");
    }
}

public class UpdateFamilyCommandValidator : AbstractValidator<UpdateFamilyCommand>
{
    public UpdateFamilyCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Family ID is required");

        RuleFor(x => x.FamilyName)
            .NotEmpty().WithMessage("Family name is required")
            .MaximumLength(150).WithMessage("Family name must not exceed 150 characters");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters");

        RuleFor(x => x.FamilyCode)
            .MaximumLength(30).WithMessage("Family code must not exceed 30 characters")
            .Matches("^[A-Za-z0-9-]+$").WithMessage("Family code may contain only letters, numbers, and hyphens")
            .When(x => !string.IsNullOrWhiteSpace(x.FamilyCode));

        RuleFor(x => x.Origin).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(100);
        RuleFor(x => x.Region).MaximumLength(100);
        RuleFor(x => x.TimeZoneId)
            .MaximumLength(100)
            .Must(FamilyTimeZoneRules.IsValid)
            .WithMessage("A valid time zone ID is required.")
            .When(x => x.TimeZoneId != null);
    }
}

internal static class FamilyTimeZoneRules
{
    public static bool IsValid(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return false;

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}

public class CreatePersonCommandValidator : AbstractValidator<CreatePersonCommand>
{
    public CreatePersonCommandValidator()
    {
        RuleFor(x => x.FamilyId)
            .NotEmpty().WithMessage("Family ID is required");

        RuleFor(x => x.Gender).IsInEnum();
        RuleFor(x => x.DateOfBirthPrecision).IsInEnum();
        RuleFor(x => x.DateOfDeathPrecision).IsInEnum();

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required")
            .MaximumLength(50).WithMessage("First name must not exceed 50 characters");

        RuleFor(x => x.LastName)
            .MaximumLength(50).WithMessage("Last name must not exceed 50 characters");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Email must be a valid email address")
            .When(x => !string.IsNullOrEmpty(x.Email));

        RuleFor(x => x.DateOfBirth)
            .Must((command, value) => !PersonLifecycleRules.IsFuture(value, command.DateOfBirthPrecision))
            .WithMessage("Date of birth cannot be in the future.");
        RuleFor(x => x.DateOfDeath)
            .Must((command, value) => !PersonLifecycleRules.IsFuture(value, command.DateOfDeathPrecision))
            .WithMessage("Date of death cannot be in the future.");
        RuleFor(x => x.DateOfDeath)
            .Must((command, value) => !PersonLifecycleRules.DeathPrecedesBirth(
                command.DateOfBirth, command.DateOfBirthPrecision, value, command.DateOfDeathPrecision))
            .WithMessage("Date of death cannot precede date of birth.");
        RuleFor(x => x.MiddleName).MaximumLength(50);
        RuleFor(x => x.PlaceOfBirth).MaximumLength(200);
        RuleFor(x => x.PlaceOfDeath).MaximumLength(200);
        RuleFor(x => x.Biography).MaximumLength(4000);
        RuleFor(x => x.Occupation).MaximumLength(200);
        RuleFor(x => x.Education).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Visibility).IsInEnum();
    }
}

public class UpdatePersonCommandValidator : AbstractValidator<UpdatePersonCommand>
{
    public UpdatePersonCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Person ID is required");

        RuleFor(x => x.FamilyId)
            .NotEqual(Guid.Empty)
            .When(x => x.FamilyId.HasValue)
            .WithMessage("Primary family ID cannot be empty.");

        RuleFor(x => x.Gender).IsInEnum();
        RuleFor(x => x.DateOfBirthPrecision).IsInEnum();
        RuleFor(x => x.DateOfDeathPrecision).IsInEnum();

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required")
            .MaximumLength(50).WithMessage("First name must not exceed 50 characters");

        RuleFor(x => x.LastName)
            .MaximumLength(50).WithMessage("Last name must not exceed 50 characters");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Email must be a valid email address")
            .When(x => !string.IsNullOrEmpty(x.Email));
        RuleFor(x => x.DateOfBirth)
            .Must((command, value) => !PersonLifecycleRules.IsFuture(value, command.DateOfBirthPrecision))
            .WithMessage("Date of birth cannot be in the future.");
        RuleFor(x => x.DateOfDeath)
            .Must((command, value) => !PersonLifecycleRules.IsFuture(value, command.DateOfDeathPrecision))
            .WithMessage("Date of death cannot be in the future.");
        RuleFor(x => x.DateOfDeath)
            .Must((command, value) => !PersonLifecycleRules.DeathPrecedesBirth(
                command.DateOfBirth, command.DateOfBirthPrecision, value, command.DateOfDeathPrecision))
            .WithMessage("Date of death cannot precede date of birth.");
        RuleFor(x => x.MiddleName).MaximumLength(50);
        RuleFor(x => x.PlaceOfBirth).MaximumLength(200);
        RuleFor(x => x.PlaceOfDeath).MaximumLength(200);
        RuleFor(x => x.Biography).MaximumLength(4000);
        RuleFor(x => x.Occupation).MaximumLength(200);
        RuleFor(x => x.Education).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Visibility).IsInEnum();
    }
}

public class CreateRelationshipCommandValidator : AbstractValidator<CreateRelationshipCommand>
{
    public CreateRelationshipCommandValidator()
    {
        RuleFor(x => x.PersonId)
            .NotEmpty().WithMessage("Person ID is required")
            .When(x => x.FromPersonId == Guid.Empty);

        RuleFor(x => x.RelatedPersonId)
            .NotEmpty().WithMessage("Related person ID is required")
            .NotEqual(x => x.PersonId).WithMessage("Related person cannot be the same as the person")
            .When(x => x.ToPersonId == Guid.Empty);

        RuleFor(x => x.FromPersonId)
            .NotEmpty().WithMessage("From person ID is required")
            .When(x => x.PersonId == Guid.Empty);

        RuleFor(x => x.ToPersonId)
            .NotEmpty().WithMessage("To person ID is required")
            .When(x => x.RelatedPersonId == Guid.Empty);

        RuleFor(x => x.ToPersonId)
            .NotEqual(x => x.FromPersonId).WithMessage("To person cannot be the same as from person")
            .When(x => x.FromPersonId != Guid.Empty && x.ToPersonId != Guid.Empty);

        RuleFor(x => x.RelationshipTypeId)
            .InclusiveBetween(1, 32).WithMessage("Relationship type is invalid")
            .When(x => x.RelationshipTypeId.HasValue);

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date must be on or after start date")
            .When(x => x.EndDate.HasValue && x.StartDate.HasValue);
    }
}

public class CreateLocationCommandValidator : AbstractValidator<CreateLocationCommand>
{
    public CreateLocationCommandValidator()
    {
        RuleFor(x => x.LocationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Village).MaximumLength(100);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.State).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(100);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);
        RuleFor(x => x.ResidenceEndDate)
            .GreaterThanOrEqualTo(x => x.ResidenceStartDate)
            .When(x => x.ResidenceStartDate.HasValue && x.ResidenceEndDate.HasValue);
    }
}

public class UpdateLocationCommandValidator : AbstractValidator<UpdateLocationCommand>
{
    public UpdateLocationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.LocationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Village).MaximumLength(100);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.State).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(100);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);
        RuleFor(x => x.ResidenceEndDate)
            .GreaterThanOrEqualTo(x => x.ResidenceStartDate)
            .When(x => x.ResidenceStartDate.HasValue && x.ResidenceEndDate.HasValue);
    }
}

public class ShareFamilyCommandValidator : AbstractValidator<ShareFamilyCommand>
{
    public ShareFamilyCommandValidator()
    {
        RuleFor(x => x.FamilyId).NotEmpty();
        RuleFor(x => x.SharedWithUserId).NotEmpty();
        RuleFor(x => x.AccessLevel).IsInEnum().Must(level => level != FamilyTree.Domain.Enums.FamilyAccessLevel.Owner)
            .WithMessage("Owner access is assigned when the family is created");
        RuleFor(x => x.ExpiryDate).GreaterThan(DateTime.UtcNow).When(x => x.ExpiryDate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class UpdateFamilySharingCommandValidator : AbstractValidator<UpdateFamilySharingCommand>
{
    public UpdateFamilySharingCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.AccessLevel).IsInEnum().Must(level => level != FamilyTree.Domain.Enums.FamilyAccessLevel.Owner);
        RuleFor(x => x.ExpiryDate).GreaterThan(DateTime.UtcNow).When(x => x.ExpiryDate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public class CreateFamilyEventCommandValidator : AbstractValidator<CreateFamilyEventCommand>
{
    public CreateFamilyEventCommandValidator()
    {
        RuleFor(x => x.FamilyId).NotEmpty().WithMessage("Family ID is required");
        RuleFor(x => x.EventType).IsInEnum().WithMessage("Event type is invalid");
        RuleFor(x => x.EventDate).NotEmpty().WithMessage("Event date is required");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Location).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
    }
}

public class UpdateFamilyEventCommandValidator : AbstractValidator<UpdateFamilyEventCommand>
{
    public UpdateFamilyEventCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Event ID is required");
        RuleFor(x => x.EventType).IsInEnum().WithMessage("Event type is invalid");
        RuleFor(x => x.EventDate).NotEmpty().WithMessage("Event date is required");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Location).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
    }
}

public class CreateMarriageCommandValidator : AbstractValidator<CreateMarriageCommand>
{
    public CreateMarriageCommandValidator()
    {
        RuleFor(x => x.FamilyId).NotEmpty().WithMessage("Family ID is required");
        RuleFor(x => x.Person1Id).NotEmpty().WithMessage("First person ID is required");
        RuleFor(x => x.Person2Id)
            .NotEmpty().WithMessage("Second person ID is required")
            .NotEqual(x => x.Person1Id).WithMessage("Marriage participants must be different");
        RuleFor(x => x.MarriagePlace).MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(500);
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.MarriageDate)
            .WithMessage("End date must be on or after the marriage date")
            .When(x => x.EndDate.HasValue && x.MarriageDate.HasValue);
    }
}

public class UpdateMarriageCommandValidator : AbstractValidator<UpdateMarriageCommand>
{
    public UpdateMarriageCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Marriage ID is required");
        RuleFor(x => x.MarriagePlace).MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(500);
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.MarriageDate)
            .WithMessage("End date must be on or after the marriage date")
            .When(x => x.EndDate.HasValue && x.MarriageDate.HasValue);
        RuleFor(x => x.EndReason)
            .NotEmpty().WithMessage("End reason is required when ending a marriage")
            .When(x => x.EndDate.HasValue);
    }
}

public class CreateAddressCommandValidator : AbstractValidator<CreateAddressCommand>
{
    public CreateAddressCommandValidator()
    {
        RuleFor(x => x.PersonId)
            .NotEmpty().WithMessage("Person ID is required");

        RuleFor(x => x.AddressLine1)
            .NotEmpty().WithMessage("Address line 1 is required")
            .MaximumLength(100).WithMessage("Address line 1 must not exceed 100 characters");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("City is required")
            .MaximumLength(50).WithMessage("City must not exceed 50 characters");

        RuleFor(x => x.Country)
            .NotEmpty().WithMessage("Country is required");
    }
}

public static class PasswordPolicy
{
    public const int MinimumLength = 12;

    // BCrypt only uses the first 72 bytes, so longer passwords are rejected, never truncated.
    public const int MaximumBytes = 72;

    // Common passwords that are long enough to pass the length rule.
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password1234", "password12345", "password123456", "passwordpassword", "passw0rd1234",
        "123456789012", "1234567890123", "12345678901234", "111111111111", "000000000000",
        "qwertyuiop12", "qwertyuiopas", "qwertyuiop123", "asdfghjkl123", "1q2w3e4r5t6y",
        "iloveyou1234", "welcome12345", "letmein12345", "administrator", "adminadmin123",
        "changeme1234", "familytree123", "familytree1234", "abcdefghijkl", "abc123abc123"
    };

    public static bool IsCommon(string? password)
    {
        if (string.IsNullOrEmpty(password))
            return false;
        var trimmed = password.Trim();
        return CommonPasswords.Contains(trimmed) || trimmed.Distinct().Count() <= 2;
    }
}

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Email must be a valid email address");

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(PasswordPolicy.MinimumLength)
                .WithMessage($"Password must be at least {PasswordPolicy.MinimumLength} characters")
            .Must(password => Encoding.UTF8.GetByteCount(password) <= PasswordPolicy.MaximumBytes)
                .WithMessage($"Password must be at most {PasswordPolicy.MaximumBytes} bytes long")
            .Must(password => !PasswordPolicy.IsCommon(password))
                .WithMessage("Password is too common. Choose a longer, less predictable password");

        RuleFor(x => x)
            .Must(command => !string.Equals(command.Password?.Trim(), command.Email?.Trim(), StringComparison.OrdinalIgnoreCase))
            .WithName("Password")
            .WithMessage("Password must not be the same as the email address");

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required");
    }
}

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Email must be a valid email address");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required");
    }
}

public class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    public CreateDocumentCommandValidator()
    {
        RuleFor(x => x.PersonId)
            .NotEmpty().WithMessage("Person ID is required");

        RuleFor(x => x.DocumentName)
            .NotEmpty().MaximumLength(200);

        RuleFor(x => x.DocumentType)
            .NotEmpty().MaximumLength(50);

        RuleFor(x => x.FilePath)
            .NotEmpty().WithMessage("File path is required");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.AccessLevel).IsInEnum();
    }
}

public class UpdateDocumentCommandValidator : AbstractValidator<UpdateDocumentCommand>
{
    public UpdateDocumentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DocumentName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DocumentType).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.AccessLevel).IsInEnum();
    }
}

public class UploadPersonDocumentCommandValidator : AbstractValidator<UploadPersonDocumentCommand>
{
    public UploadPersonDocumentCommandValidator()
    {
        RuleFor(x => x.PersonId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty();
        RuleFor(x => x.ContentType).NotEmpty();
        RuleFor(x => x.Content).NotEmpty();
        RuleFor(x => x.Content).Must(content => content.LongLength <= 50_000_000)
            .WithMessage("Document size must not exceed 50 MB");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.AccessLevel).IsInEnum();
    }
}
