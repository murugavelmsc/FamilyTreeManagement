using FamilyTree.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace FamilyTree.Domain.Entities;

public class Person : BaseEntity
{
    // Current family context used by the app for assignments and permissions.
    // Birth family is a permanent person attribute; spouse family is derived from marriage records.
    public Guid FamilyId { get; set; }
    public Guid? BirthFamilyId { get; set; }
    public Guid? OriginalFamilyId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    [NotMapped]
    public string DisplayName => string.Join(" ", new[] { FirstName, MiddleName, LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));
    [NotMapped]
    public Guid? LineageFamilyId => OriginalFamilyId ?? FamilyId;
    [NotMapped]
    public int? Age => CalculateAge(DateOfBirth, DateTime.UtcNow);
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DatePrecision DateOfBirthPrecision { get; set; } = DatePrecision.Exact;
    public string? PlaceOfBirth { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public DatePrecision DateOfDeathPrecision { get; set; } = DatePrecision.Exact;
    public string? PlaceOfDeath { get; set; }
    public bool IsDeceased { get; set; }
    public string? Biography { get; set; }
    public string? Occupation { get; set; }
    public string? Education { get; set; }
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
    [NotMapped]
    public bool IsLiving { get => !IsDeceased; set { IsDeceased = !value; IsAlive = value; } }
    [NotMapped]
    public string? Photo { get => ProfileImage; set => ProfileImage = value; }

    public static int? CalculateAge(DateTime? dateOfBirth, DateTime? asOfDate = null)
    {
        if (!dateOfBirth.HasValue)
            return null;

        var referenceDate = asOfDate ?? DateTime.UtcNow;
        var dob = dateOfBirth.Value;

        if (dob > referenceDate)
            return null;

        var age = referenceDate.Year - dob.Year;
        if (referenceDate.Month < dob.Month || (referenceDate.Month == dob.Month && referenceDate.Day < dob.Day))
            age--;

        return age >= 0 ? age : null;
    }

    // Navigation properties
    public Family? Family { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();
    public ICollection<Location> Locations { get; set; } = new List<Location>();
    public ICollection<Media> Media { get; set; } = new List<Media>();
    public ICollection<PersonName> Names { get; set; } = new List<PersonName>();
    public ICollection<PersonFamilyMembership> FamilyMemberships { get; set; } = new List<PersonFamilyMembership>();
    
    // Relationships - Self-referencing
    public ICollection<PersonRelationship> RelationshipsAsSource { get; set; } = new List<PersonRelationship>();
    public ICollection<PersonRelationship> RelationshipsAsTarget { get; set; } = new List<PersonRelationship>();
}
