using FamilyTree.Domain.Enums;

namespace FamilyTree.Domain.Entities;

public class FamilyEvent : BaseEntity
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public Guid? LocationId { get; set; }
    public EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string? Location { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Navigation properties
    public Family? Family { get; set; }
    public Person? Person { get; set; }
    public Location? LocationEntity { get; set; }
}
