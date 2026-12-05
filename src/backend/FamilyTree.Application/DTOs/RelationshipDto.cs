using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class RelationshipDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public Guid RelatedPersonId { get; set; }
    public Guid FromPersonId { get; set; }
    public Guid ToPersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public int RelationshipTypeId { get; set; }
    public RelationshipCategory Category { get; set; }
    public RelationshipSubtype? Subtype { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class CreateRelationshipDto
{
    public Guid PersonId { get; set; }
    public Guid RelatedPersonId { get; set; }
    public Guid FromPersonId { get; set; }
    public Guid ToPersonId { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public int RelationshipTypeId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string? Notes { get; set; }
}

public class UpdateRelationshipDto
{
    public Guid Id { get; set; }
    public RelationshipType RelationshipType { get; set; }
    public int RelationshipTypeId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsCurrent { get; set; }
    public string? Notes { get; set; }
}
