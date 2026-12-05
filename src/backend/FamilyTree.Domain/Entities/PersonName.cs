namespace FamilyTree.Domain.Entities;

using FamilyTree.Domain.Enums;

public class PersonName : BaseEntity
{
    public Guid PersonId { get; set; }
    public NameType NameType { get; set; } = NameType.BirthName;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }

    public Person? Person { get; set; }
}
