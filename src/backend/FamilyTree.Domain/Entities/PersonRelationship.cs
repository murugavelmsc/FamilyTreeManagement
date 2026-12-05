using FamilyTree.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace FamilyTree.Domain.Entities;

public class PersonRelationship : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid RelatedPersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public RelationshipCategory Category { get; set; }
    public RelationshipSubtype? Subtype { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }

    [NotMapped]
    public Guid FromPersonId { get => PersonId; set => PersonId = value; }
    [NotMapped]
    public Guid ToPersonId { get => RelatedPersonId; set => RelatedPersonId = value; }
    [NotMapped]
    public int RelationshipTypeId { get => (int)RelationshipType; set => RelationshipType = (RelationshipType)value; }
    [NotMapped]
    public bool IsCurrent => !EndDate.HasValue || EndDate.Value > DateTime.UtcNow;

    // Navigation properties
    public Person? Person { get; set; }
    public Person? RelatedPerson { get; set; }
}
