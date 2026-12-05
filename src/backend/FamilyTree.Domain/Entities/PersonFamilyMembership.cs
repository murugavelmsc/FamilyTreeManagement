namespace FamilyTree.Domain.Entities;

using FamilyTree.Domain.Enums;

public class PersonFamilyMembership : BaseEntity
{
    public Guid PersonId { get; set; }
    public Guid FamilyId { get; set; }
    public MembershipType MembershipType { get; set; } = MembershipType.Lineage;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsPrimary { get; set; }

    public Person? Person { get; set; }
    public Family? Family { get; set; }
}
