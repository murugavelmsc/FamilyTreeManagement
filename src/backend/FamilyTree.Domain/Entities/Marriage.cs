using System.ComponentModel.DataAnnotations.Schema;
using FamilyTree.Domain.Enums;

namespace FamilyTree.Domain.Entities;

public class Marriage : BaseEntity
{
    public Guid FamilyId { get; set; }
    public Guid Person1Id { get; set; }
    public Guid Person2Id { get; set; }
    public DateTime? MarriageDate { get; set; }
    public string? MarriagePlace { get; set; }
    public MarriageType? MarriageType { get; set; }
    public DateTime? EndDate { get; set; }
    public MarriageEndReason? EndReason { get; set; }
    public string? Notes { get; set; }

    [NotMapped]
    public DateTime? WeddingDate => MarriageDate;

    [NotMapped]
    public bool IsCurrentlyMarried => !EndDate.HasValue || EndDate.Value > DateTime.UtcNow;

    [NotMapped]
    public string MaritalStatus => GetMaritalStatus();

    [NotMapped]
    public string? WeddingLocation => MarriagePlace;

    // Navigation properties
    public Family? Family { get; set; }
    public Person? Person1 { get; set; }
    public Person? Person2 { get; set; }

    private string GetMaritalStatus()
    {
        if (!MarriageDate.HasValue)
            return "Not married";

        if (EndDate.HasValue && EndDate.Value <= DateTime.UtcNow)
        {
            return EndReason switch
            {
                MarriageEndReason.Divorce => "Divorced",
                MarriageEndReason.Widowed => "Widowed",
                MarriageEndReason.Annulment => "Annulled",
                MarriageEndReason.Separation => "Separated",
                _ => "Ended"
            };
        }

        return "Married";
    }
}
