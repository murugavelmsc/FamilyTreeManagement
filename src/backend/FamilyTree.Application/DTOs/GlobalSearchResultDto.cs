using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class GlobalSearchResultDto
{
    public Guid PersonId { get; set; }
    public Guid FamilyId { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string FamilyName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Occupation { get; set; }
    public string? Location { get; set; }
    public int? Generation { get; set; }
    public IEnumerable<string> Relationships { get; set; } = Array.Empty<string>();
    public IEnumerable<string> Events { get; set; } = Array.Empty<string>();
}
