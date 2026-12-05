using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.Rules;

public readonly record struct NormalizedRelationship(
    Guid PersonId,
    Guid RelatedPersonId,
    RelationshipCategory Category,
    RelationshipSubtype Subtype,
    RelationshipType RelationshipType);

public static class RelationshipNormalizer
{
    public static NormalizedRelationship Normalize(
        Guid fromPersonId,
        Guid toPersonId,
        RelationshipType requestedType)
    {
        if (fromPersonId == Guid.Empty || toPersonId == Guid.Empty || fromPersonId == toPersonId)
            throw new InvalidOperationException("A person cannot have a relationship with themself.");

        return requestedType switch
        {
            RelationshipType.Father or RelationshipType.Mother or RelationshipType.Parent =>
                ParentChild(fromPersonId, toPersonId, RelationshipSubtype.Biological),
            RelationshipType.AdoptiveParent =>
                ParentChild(fromPersonId, toPersonId, RelationshipSubtype.Adoptive),
            RelationshipType.StepFather or RelationshipType.StepMother =>
                ParentChild(fromPersonId, toPersonId, RelationshipSubtype.Step),
            RelationshipType.Guardian =>
                ParentChild(fromPersonId, toPersonId, RelationshipSubtype.Foster),
            RelationshipType.Son or RelationshipType.Daughter or RelationshipType.Child or RelationshipType.BiologicalChild =>
                ParentChild(toPersonId, fromPersonId, RelationshipSubtype.Biological),
            RelationshipType.AdoptedChild =>
                ParentChild(toPersonId, fromPersonId, RelationshipSubtype.Adoptive),
            RelationshipType.StepChild =>
                ParentChild(toPersonId, fromPersonId, RelationshipSubtype.Step),
            RelationshipType.FosterChild =>
                ParentChild(toPersonId, fromPersonId, RelationshipSubtype.Foster),
            RelationshipType.Brother or RelationshipType.Sister =>
                Sibling(fromPersonId, toPersonId, RelationshipSubtype.UnknownSibling),
            RelationshipType.HalfBrother or RelationshipType.HalfSister =>
                Sibling(fromPersonId, toPersonId, RelationshipSubtype.HalfSibling),
            RelationshipType.Sibling =>
                Sibling(fromPersonId, toPersonId, RelationshipSubtype.UnknownSibling),
            RelationshipType.Husband or RelationshipType.Wife or RelationshipType.Spouse or RelationshipType.Partner =>
                throw new InvalidOperationException("Spouse relationships are created from marriage records."),
            _ => throw new InvalidOperationException("Derived relationships must be calculated from basic family links.")
        };
    }

    public static NormalizedRelationship FromStored(PersonRelationship relationship)
    {
        if (relationship.Category == RelationshipCategory.ParentChild)
            return ParentChild(relationship.PersonId, relationship.RelatedPersonId,
                relationship.Subtype ?? RelationshipSubtype.Biological);
        if (relationship.Category == RelationshipCategory.Sibling)
            return Sibling(relationship.PersonId, relationship.RelatedPersonId,
                relationship.Subtype ?? RelationshipSubtype.UnknownSibling);

        throw new InvalidOperationException("Legacy relationship records are not canonical links.");
    }

    private static NormalizedRelationship ParentChild(Guid parentId, Guid childId, RelationshipSubtype subtype) =>
        new(parentId, childId, RelationshipCategory.ParentChild, subtype, RelationshipType.Parent);

    private static NormalizedRelationship Sibling(Guid firstPersonId, Guid secondPersonId, RelationshipSubtype subtype)
    {
        var ordered = firstPersonId.CompareTo(secondPersonId) < 0
            ? (firstPersonId, secondPersonId)
            : (secondPersonId, firstPersonId);
        return new NormalizedRelationship(
            ordered.Item1,
            ordered.Item2,
            RelationshipCategory.Sibling,
            subtype,
            RelationshipType.Sibling);
    }
}
