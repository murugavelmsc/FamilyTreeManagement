using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class FamilySharingDto
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid SharedWithUserId { get; set; }
    public FamilyAccessLevel AccessLevel { get; set; }
    public DateTime SharedDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Notes { get; set; }
    public string? SharedWithUserEmail { get; set; }
    public string? FamilyName { get; set; }
}
