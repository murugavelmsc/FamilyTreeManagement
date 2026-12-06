using FamilyTree.Domain.Enums;

namespace FamilyTree.Domain.Entities;

public class FamilyContribution : BaseEntity
{
    public Guid FamilyId { get; set; }
    public Guid SubmittedByUserId { get; set; }
    public string ProposalType { get; set; } = "PersonCreate";
    public string ProposedData { get; set; } = string.Empty;
    public ContributionStatus Status { get; set; } = ContributionStatus.Pending;
    public DateTime SubmittedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
}
