namespace FamilyTree.Domain.Entities;

public class Location : BaseEntity
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string? Street { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Village { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? ResidenceStartDate { get; set; }
    public DateTime? ResidenceEndDate { get; set; }
    public string? LocationType { get; set; } // BirthPlace, Residence, MarriagePlace, etc.

    // Navigation properties
    public Family? Family { get; set; }
    public Person? Person { get; set; }
}
