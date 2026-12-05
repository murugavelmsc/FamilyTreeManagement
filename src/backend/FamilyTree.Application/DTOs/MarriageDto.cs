using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class MarriageDto
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid Person1Id { get; set; }
    public Guid Person2Id { get; set; }
    public DateTime? MarriageDate { get; set; }
    public DateTime? WeddingDate { get; set; }
    public string? MarriagePlace { get; set; }
    public string? WeddingLocation { get; set; }
    public MarriageType? MarriageType { get; set; }
    public DateTime? EndDate { get; set; }
    public MarriageEndReason? EndReason { get; set; }
    public string? MaritalStatus { get; set; }
    public string? Notes { get; set; }
    public string? Person1Name { get; set; }
    public string? Person2Name { get; set; }
}
