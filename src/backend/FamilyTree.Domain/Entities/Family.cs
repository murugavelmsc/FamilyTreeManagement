namespace FamilyTree.Domain.Entities;

public class Family : BaseEntity
{
    public string FamilyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FamilyCode { get; set; } = string.Empty;
    public string? Origin { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public bool IsPrivate { get; set; } = true;
    public Guid OwnerId { get; set; }
    public string TimeZoneId { get; set; } = "UTC";

    // Navigation properties
    public ICollection<Person> Members { get; set; } = new List<Person>();
    public ICollection<Marriage> Marriages { get; set; } = new List<Marriage>();
    public ICollection<Location> Locations { get; set; } = new List<Location>();
    public ICollection<Media> Media { get; set; } = new List<Media>();
    public ICollection<FamilySharing> SharedWith { get; set; } = new List<FamilySharing>();
}
