namespace FamilyTree.Application.DTOs;

public class AncestorGenerationDto
{
    public int Generation { get; set; }
    public IEnumerable<PersonDto> Persons { get; set; } = Array.Empty<PersonDto>();
}
