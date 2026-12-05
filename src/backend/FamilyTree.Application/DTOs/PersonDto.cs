using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class PersonNameDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public NameType NameType { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public bool IsCurrent { get; set; }
}

public class PersonFamilyMembershipDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public Guid FamilyId { get; set; }
    public MembershipType MembershipType { get; set; }
    public bool IsPrimary { get; set; }
}

public class PersonDto
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid? BirthFamilyId { get; set; }
    public Guid? OriginalFamilyId { get; set; }
    public Guid? LineageFamilyId { get; set; }
    public List<PersonNameDto> Names { get; set; } = new();
    public List<PersonFamilyMembershipDto> FamilyMemberships { get; set; } = new();
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DatePrecision DateOfBirthPrecision { get; set; }
    public int? Age { get; set; }
    public string? PlaceOfBirth { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public DatePrecision DateOfDeathPrecision { get; set; }
    public bool IsDeceased { get; set; }
    public string? PlaceOfDeath { get; set; }
    public bool IsLiving { get; set; }
    public string? Biography { get; set; }
    public string? Occupation { get; set; }
    public string? Education { get; set; }
    public string? Photo { get; set; }
    public string? Notes { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsAlive { get; set; }
    public PersonVisibility Visibility { get; set; }
    public bool HideDateOfBirth { get; set; }
    public bool HidePhone { get; set; }
    public bool HideEmail { get; set; }
    public bool HideAddress { get; set; }
    public bool HideDocuments { get; set; }
    public bool HideProfile { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
}

public class CreatePersonDto
{
    public Guid FamilyId { get; set; }
    public Guid? BirthFamilyId { get; set; }
    public Guid? OriginalFamilyId { get; set; }
    public List<PersonNameDto>? Names { get; set; }
    public List<PersonFamilyMembershipDto>? FamilyMemberships { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DatePrecision DateOfBirthPrecision { get; set; } = DatePrecision.Exact;
    public string? PlaceOfBirth { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public DatePrecision DateOfDeathPrecision { get; set; } = DatePrecision.Exact;
    public bool IsDeceased { get; set; }
    public string? PlaceOfDeath { get; set; }
    public string? Biography { get; set; }
    public string? Occupation { get; set; }
    public string? Education { get; set; }
    public string? Photo { get; set; }
    public string? Notes { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsAlive { get; set; }
    public PersonVisibility Visibility { get; set; } = PersonVisibility.FamilyOnly;
    public bool HideDateOfBirth { get; set; }
    public bool HidePhone { get; set; }
    public bool HideEmail { get; set; }
    public bool HideAddress { get; set; }
    public bool HideDocuments { get; set; }
    public bool HideProfile { get; set; }
    public bool ConfirmPossibleDuplicate { get; set; }
}

public class UpdatePersonDto
{
    public Guid Id { get; set; }
    public Guid? FamilyId { get; set; }
    public Guid? BirthFamilyId { get; set; }
    public Guid? OriginalFamilyId { get; set; }
    public List<PersonNameDto>? Names { get; set; }
    public List<PersonFamilyMembershipDto>? FamilyMemberships { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DatePrecision DateOfBirthPrecision { get; set; } = DatePrecision.Exact;
    public string? PlaceOfBirth { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public DatePrecision DateOfDeathPrecision { get; set; } = DatePrecision.Exact;
    public bool IsDeceased { get; set; }
    public string? PlaceOfDeath { get; set; }
    public string? Biography { get; set; }
    public string? Occupation { get; set; }
    public string? Education { get; set; }
    public string? Photo { get; set; }
    public string? Notes { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsAlive { get; set; }
    public PersonVisibility Visibility { get; set; } = PersonVisibility.FamilyOnly;
    public bool HideDateOfBirth { get; set; }
    public bool HidePhone { get; set; }
    public bool HideEmail { get; set; }
    public bool HideAddress { get; set; }
    public bool HideDocuments { get; set; }
    public bool HideProfile { get; set; }
    public bool ConfirmPossibleDuplicate { get; set; }
}

public class PersonLifecycleCheckDto
{
    public int PossibleDuplicateCount { get; set; }
    public List<string> Warnings { get; set; } = new();
}
