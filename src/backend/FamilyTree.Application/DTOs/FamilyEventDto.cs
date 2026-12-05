using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class FamilyEventDto
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public Guid? LocationId { get; set; }
    public EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string? Location { get; set; }
    public string? LocationName { get; set; }
    public string? PersonName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? CreatedByUser { get; set; }
    public bool IsDeleted { get; set; }
}
