using FamilyTree.Domain.Enums;

namespace FamilyTree.Domain.Entities;

public class FamilySharing : BaseEntity
{
    public Guid FamilyId { get; set; }
    public Guid SharedWithUserId { get; set; }
    public FamilyAccessLevel AccessLevel { get; set; }
    public DateTime SharedDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Notes { get; set; }

    // Navigation properties
    public Family? Family { get; set; }
    public User? SharedWithUser { get; set; }
}
