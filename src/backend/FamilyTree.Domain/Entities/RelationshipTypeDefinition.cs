namespace FamilyTree.Domain.Entities;

public class RelationshipTypeDefinition
{
    public int RelationshipTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDirectional { get; set; }
}
