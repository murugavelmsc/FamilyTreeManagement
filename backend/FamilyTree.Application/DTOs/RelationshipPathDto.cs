using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public sealed class RelationshipPathPersonDto
{
    public Guid PersonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public string RelationshipToNext { get; set; } = string.Empty;
}

public sealed class RelationshipPathDto
{
    public bool Found { get; set; }
    public int Degrees { get; set; }
    public string RelationshipLabel { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public IReadOnlyList<RelationshipPathPersonDto> Path { get; set; } = Array.Empty<RelationshipPathPersonDto>();
}
