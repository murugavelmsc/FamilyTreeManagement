using FamilyTree.Application.DTOs;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.Rules;

public static class RelationshipPathFinder
{
    private sealed record Edge(Guid TargetId, string Label, string Kind);

    public static RelationshipPathDto Find(
        Guid sourcePersonId,
        Guid targetPersonId,
        IReadOnlyCollection<Person> people,
        IReadOnlyCollection<PersonRelationship> relationships,
        IReadOnlyCollection<Marriage> marriages)
    {
        var peopleById = people.ToDictionary(person => person.Id);
        if (!peopleById.TryGetValue(sourcePersonId, out var source) ||
            !peopleById.TryGetValue(targetPersonId, out var target))
        {
            return NotFound();
        }

        if (sourcePersonId == targetPersonId)
        {
            return new RelationshipPathDto
            {
                Found = true,
                Degrees = 0,
                RelationshipLabel = "Self",
                Summary = $"{source.DisplayName} is the same person.",
                Path = [new RelationshipPathPersonDto
                {
                    PersonId = source.Id,
                    Name = source.DisplayName,
                    Gender = source.Gender
                }]
            };
        }

        var adjacency = new Dictionary<Guid, List<Edge>>();
        void AddEdge(Guid from, Guid to, string label, string kind)
        {
            if (!peopleById.ContainsKey(from) || !peopleById.ContainsKey(to) || from == to)
                return;
            if (!adjacency.TryGetValue(from, out var edges))
                adjacency[from] = edges = [];
            if (!edges.Any(edge => edge.TargetId == to && edge.Kind == kind))
                edges.Add(new Edge(to, label, kind));
        }

        string ParentLabel(Person person) => person.Gender switch
        {
            Gender.Male => "Father",
            Gender.Female => "Mother",
            _ => "Parent"
        };
        string ChildLabel(Person person) => person.Gender switch
        {
            Gender.Male => "Son",
            Gender.Female => "Daughter",
            _ => "Child"
        };
        string SiblingLabel(Person person) => person.Gender switch
        {
            Gender.Male => "Brother",
            Gender.Female => "Sister",
            _ => "Sibling"
        };
        string SpouseLabel(Person person) => person.Gender switch
        {
            Gender.Male => "Husband",
            Gender.Female => "Wife",
            _ => "Spouse"
        };

        foreach (var relationship in relationships)
        {
            if (relationship.Category == RelationshipCategory.ParentChild)
            {
                if (!peopleById.TryGetValue(relationship.PersonId, out var parent) ||
                    !peopleById.TryGetValue(relationship.RelatedPersonId, out var child))
                    continue;

                AddEdge(parent.Id, child.Id, ChildLabel(child), "down");
                AddEdge(child.Id, parent.Id, ParentLabel(parent), "up");
            }
            else if (relationship.Category == RelationshipCategory.Sibling)
            {
                if (!peopleById.TryGetValue(relationship.PersonId, out var first) ||
                    !peopleById.TryGetValue(relationship.RelatedPersonId, out var second))
                    continue;

                AddEdge(first.Id, second.Id, SiblingLabel(second), "sibling");
                AddEdge(second.Id, first.Id, SiblingLabel(first), "sibling");
            }
        }

        foreach (var marriage in marriages)
        {
            if (!peopleById.TryGetValue(marriage.Person1Id, out var first) ||
                !peopleById.TryGetValue(marriage.Person2Id, out var second))
                continue;

            AddEdge(first.Id, second.Id, SpouseLabel(second), "spouse");
            AddEdge(second.Id, first.Id, SpouseLabel(first), "spouse");
        }

        var previous = new Dictionary<Guid, (Guid From, string Label, string Kind)>();
        var visited = new HashSet<Guid> { sourcePersonId };
        var queue = new Queue<Guid>();
        queue.Enqueue(sourcePersonId);

        while (queue.Count > 0 && !visited.Contains(targetPersonId))
        {
            var currentId = queue.Dequeue();
            if (!adjacency.TryGetValue(currentId, out var neighbors))
                continue;

            foreach (var edge in neighbors
                .OrderBy(item => item.Kind == "spouse" ? 1 : 0)
                .ThenBy(item => peopleById[item.TargetId].DisplayName, StringComparer.OrdinalIgnoreCase))
            {
                if (!visited.Add(edge.TargetId))
                    continue;

                previous[edge.TargetId] = (currentId, edge.Label, edge.Kind);
                queue.Enqueue(edge.TargetId);
            }
        }

        if (!visited.Contains(targetPersonId))
            return NotFound();

        var reversed = new List<(Person Person, string LabelToNext, string Kind)>();
        var cursor = targetPersonId;
        reversed.Add((peopleById[cursor], string.Empty, string.Empty));
        while (cursor != sourcePersonId)
        {
            var link = previous[cursor];
            var current = peopleById[link.From];
            reversed[^1] = (reversed[^1].Person, reversed[^1].LabelToNext, reversed[^1].Kind);
            reversed.Add((current, link.Label, link.Kind));
            cursor = link.From;
        }
        reversed.Reverse();

        var path = reversed.Select((item, index) => new RelationshipPathPersonDto
        {
            PersonId = item.Person.Id,
            Name = item.Person.DisplayName,
            Gender = item.Person.Gender,
            RelationshipToNext = index < reversed.Count - 1 ? item.LabelToNext : string.Empty
        }).ToList();

        var kinds = reversed.Take(reversed.Count - 1).Select(item => item.Kind).ToList();
        var label = DescribeRelationship(kinds, target.Gender);
        return new RelationshipPathDto
        {
            Found = true,
            Degrees = path.Count - 1,
            RelationshipLabel = label,
            Summary = $"{target.DisplayName} is your {label.ToLowerInvariant()}.",
            Path = path
        };
    }

    private static RelationshipPathDto NotFound() => new()
    {
        Found = false,
        Degrees = 0,
        RelationshipLabel = "No recorded connection",
        Summary = "No recorded relationship path was found between these family members."
    };

    private static string DescribeRelationship(IReadOnlyList<string> kinds, Gender targetGender)
    {
        if (kinds.Count == 1)
        {
            // The path label itself is more precise than a generic degree.
            return kinds[0] switch
            {
                "spouse" => targetGender == Gender.Male ? "Husband" : targetGender == Gender.Female ? "Wife" : "Spouse",
                "sibling" => targetGender == Gender.Male ? "Brother" : targetGender == Gender.Female ? "Sister" : "Sibling",
                _ => kinds[0] == "up"
                    ? targetGender == Gender.Male ? "Father" : targetGender == Gender.Female ? "Mother" : "Parent"
                    : targetGender == Gender.Male ? "Son" : targetGender == Gender.Female ? "Daughter" : "Child"
            };
        }

        if (kinds.All(kind => kind == "up"))
        {
            var prefix = string.Concat(Enumerable.Repeat("Great-", Math.Max(0, kinds.Count - 2)));
            return $"{prefix}{(targetGender == Gender.Male ? "Grandfather" : targetGender == Gender.Female ? "Grandmother" : "Grandparent")}";
        }

        if (kinds.All(kind => kind == "down"))
        {
            var prefix = string.Concat(Enumerable.Repeat("Great-", Math.Max(0, kinds.Count - 2)));
            return $"{prefix}{(targetGender == Gender.Male ? "Grandson" : targetGender == Gender.Female ? "Granddaughter" : "Grandchild")}";
        }

        if (kinds.Count == 2 && kinds[0] == "up" && kinds[1] == "sibling")
            return targetGender == Gender.Male ? "Uncle" : targetGender == Gender.Female ? "Aunt" : "Aunt or Uncle";

        if (kinds.Count == 2 && kinds[0] == "sibling" && kinds[1] == "down")
            return targetGender == Gender.Male ? "Nephew" : targetGender == Gender.Female ? "Niece" : "Niece or Nephew";

        if (kinds.Count == 3 && kinds[0] == "up" && kinds[1] == "sibling" && kinds[2] == "down")
            return "First Cousin";

        if (kinds.Contains("spouse"))
            return "Relative by Marriage";

        if (kinds.Contains("sibling") && kinds.Contains("up") && kinds.Contains("down"))
        {
            var upward = kinds.Count(kind => kind == "up");
            var downward = kinds.Count(kind => kind == "down");
            var degree = Math.Max(1, Math.Min(upward, downward));
            var cousin = degree switch
            {
                1 => "First Cousin",
                2 => "Second Cousin",
                3 => "Third Cousin",
                _ => $"{degree}th Cousin"
            };
            var removed = Math.Abs(upward - downward);
            return removed == 0 ? cousin : $"{cousin} ({removed}x removed)";
        }

        return "Relative";
    }
}
