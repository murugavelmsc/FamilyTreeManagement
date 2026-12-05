using AutoMapper;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Mappings;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Handlers.Queries;

// Family Query Handlers
public class GetFamilyByIdQueryHandler : IRequestHandler<GetFamilyByIdQuery, FamilyDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamilyByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<FamilyDto?> Handle(GetFamilyByIdQuery request, CancellationToken cancellationToken)
    {
        var family = await _unitOfWork.Repository<Family>().GetByIdAsync(request.Id);
        return family == null ? null : _mapper.Map<FamilyDto>(family);
    }
}

public class GetAllFamiliesQueryHandler : IRequestHandler<GetAllFamiliesQuery, IEnumerable<FamilyDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAllFamiliesQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilyDto>> Handle(GetAllFamiliesQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<Family>().GetQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x =>
                x.FamilyName.Contains(request.Search) ||
                x.FamilyCode.Contains(request.Search) ||
                (x.Origin != null && x.Origin.Contains(request.Search)) ||
                (x.Country != null && x.Country.Contains(request.Search)) ||
                (x.Region != null && x.Region.Contains(request.Search)));
        }

        query = (request.SortBy?.ToLowerInvariant(), request.Descending) switch
        {
            ("createddate", true) => query.OrderByDescending(x => x.CreatedDate),
            ("createddate", false) => query.OrderBy(x => x.CreatedDate),
            (_, true) => query.OrderByDescending(x => x.FamilyName),
            _ => query.OrderBy(x => x.FamilyName)
        };

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 100);

        var families = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<FamilyDto>>(families);
    }
}

public class SearchFamiliesQueryHandler : IRequestHandler<SearchFamiliesQuery, IEnumerable<FamilyDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SearchFamiliesQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilyDto>> Handle(SearchFamiliesQuery request, CancellationToken cancellationToken)
    {
        var families = _unitOfWork.Repository<Family>().GetQueryable()
            .Where(f => f.FamilyName.Contains(request.SearchTerm) ||
                        f.FamilyCode.Contains(request.SearchTerm) ||
                        (f.Origin != null && f.Origin.Contains(request.SearchTerm)) ||
                        (f.Country != null && f.Country.Contains(request.SearchTerm)) ||
                        (f.Region != null && f.Region.Contains(request.SearchTerm)))
            .ToList();

        return _mapper.Map<IEnumerable<FamilyDto>>(families);
    }
}

// Person Query Handlers
public class GetPersonByIdQueryHandler : IRequestHandler<GetPersonByIdQuery, PersonDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetPersonByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PersonDto?> Handle(GetPersonByIdQuery request, CancellationToken cancellationToken)
    {
        var person = await _unitOfWork.Repository<Person>().GetByIdAsync(request.Id);
        return person == null ? null : _mapper.Map<PersonDto>(person);
    }
}

public class GetAllPersonsQueryHandler : IRequestHandler<GetAllPersonsQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAllPersonsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(GetAllPersonsQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<Person>().GetQueryable();

        var familyIdFilter = request.FamilyId;

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x =>
                x.FirstName.Contains(request.Search) ||
                x.LastName.Contains(request.Search) ||
                ((x.FirstName + " " + x.LastName).Contains(request.Search)));
        }

        var persons = await query
            .ToListAsync(cancellationToken);

        if (familyIdFilter.HasValue)
        {
            persons = persons
                .Where(x =>
                    x.FamilyId == familyIdFilter.Value ||
                    x.BirthFamilyId == familyIdFilter.Value ||
                    x.OriginalFamilyId == familyIdFilter.Value ||
                    x.FamilyMemberships.Any(m => m.FamilyId == familyIdFilter.Value))
                .ToList();
        }


        query = (request.SortBy?.ToLowerInvariant(), request.Descending) switch
        {
            ("dateofbirth", true) => query.OrderByDescending(x => x.DateOfBirth),
            ("dateofbirth", false) => query.OrderBy(x => x.DateOfBirth),
            ("createddate", true) => query.OrderByDescending(x => x.CreatedDate),
            ("createddate", false) => query.OrderBy(x => x.CreatedDate),
            (_, true) => query.OrderByDescending(x => x.LastName).ThenByDescending(x => x.FirstName),
            _ => query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
        };

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 100);

        persons = persons
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return _mapper.Map<IEnumerable<PersonDto>>(persons);
    }
}

public class GetPersonsByFamilyQueryHandler : IRequestHandler<GetPersonsByFamilyQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetPersonsByFamilyQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(GetPersonsByFamilyQuery request, CancellationToken cancellationToken)
    {
        var allPersons = _unitOfWork.Repository<Person>().GetQueryable()
            .Include(p => p.FamilyMemberships)
            .ToList();

        var spouseFamilyPersonIds = _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage => !marriage.IsDeleted &&
                (marriage.FamilyId == request.FamilyId || allPersons.Select(person => person.Id).Contains(marriage.Person1Id) || allPersons.Select(person => person.Id).Contains(marriage.Person2Id)) &&
                (marriage.EndDate == null || marriage.EndDate > DateTime.UtcNow))
            .SelectMany(marriage => new[] { marriage.Person1Id, marriage.Person2Id })
            .Distinct()
            .ToHashSet();

        var marriageMembershipPersonIds = _unitOfWork.Repository<PersonFamilyMembership>().GetQueryable()
            .Where(membership => !membership.IsDeleted &&
                membership.MembershipType == MembershipType.Marriage &&
                membership.FamilyId == request.FamilyId)
            .Select(membership => membership.PersonId)
            .Distinct()
            .ToHashSet();

        spouseFamilyPersonIds.UnionWith(marriageMembershipPersonIds);

        var persons = allPersons
            .Where(p =>
                p.FamilyId == request.FamilyId ||
                p.BirthFamilyId == request.FamilyId ||
                p.OriginalFamilyId == request.FamilyId ||
                p.FamilyMemberships.Any(m => m.FamilyId == request.FamilyId && m.MembershipType == MembershipType.Marriage) ||
                spouseFamilyPersonIds.Contains(p.Id))
            .ToList();

        return _mapper.Map<IEnumerable<PersonDto>>(persons);
    }
}

public class SearchPersonsByNameQueryHandler : IRequestHandler<SearchPersonsByNameQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SearchPersonsByNameQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(SearchPersonsByNameQuery request, CancellationToken cancellationToken)
    {
        var persons = _unitOfWork.Repository<Person>().GetQueryable()
            .Where(p => p.FirstName.Contains(request.FirstName) && p.LastName.Contains(request.LastName))
            .ToList();

        return _mapper.Map<IEnumerable<PersonDto>>(persons);
    }
}

// Relationship Query Handlers
public class GetRelationshipByIdQueryHandler : IRequestHandler<GetRelationshipByIdQuery, RelationshipDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetRelationshipByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<RelationshipDto?> Handle(GetRelationshipByIdQuery request, CancellationToken cancellationToken)
    {
        var relationship = await _unitOfWork.Repository<Relationship>().GetByIdAsync(request.Id);
        return relationship == null ? null : _mapper.Map<RelationshipDto>(relationship);
    }
}

public class GetRelationshipsForPersonQueryHandler : IRequestHandler<GetRelationshipsForPersonQuery, IEnumerable<RelationshipDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetRelationshipsForPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<RelationshipDto>> Handle(GetRelationshipsForPersonQuery request, CancellationToken cancellationToken)
    {
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(r => (r.PersonId == request.PersonId || r.RelatedPersonId == request.PersonId) &&
                        r.Category != RelationshipCategory.Legacy &&
                        r.PersonId != r.RelatedPersonId &&
                        (!r.EndDate.HasValue || r.EndDate > DateTime.UtcNow))
            .GroupBy(r => new { r.PersonId, r.RelatedPersonId, r.Category, r.Subtype })
            .Select(g => g.First())
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<RelationshipDto>>(relationships);
    }
}

public class GetFamilyTreeQueryHandler : IRequestHandler<GetFamilyTreeQuery, object>
{
    private readonly IFamilyTreeQueryService _queryService;

    public GetFamilyTreeQueryHandler(IUnitOfWork unitOfWork, IFamilyTreeQueryService? queryService = null)
    {
        _queryService = queryService ?? new FamilyTreeQueryService(unitOfWork, null);
    }

    public Task<object> Handle(GetFamilyTreeQuery request, CancellationToken cancellationToken) =>
        request.PersonId.HasValue
            ? _queryService.GetPersonTreeAsync(request.PersonId.Value, "both", request.Depth, cancellationToken)
            : _queryService.GetTreeAsync(request.FamilyId, cancellationToken);
}

public class GetPersonTreeQueryHandler : IRequestHandler<GetPersonTreeQuery, object>
{
    private readonly IFamilyTreeQueryService _queryService;

    public GetPersonTreeQueryHandler(IFamilyTreeQueryService queryService)
    {
        _queryService = queryService;
    }

    public Task<object> Handle(GetPersonTreeQuery request, CancellationToken cancellationToken) =>
        _queryService.GetPersonTreeAsync(request.PersonId, request.Direction, request.Generations, cancellationToken);
}

public class FamilyTreeQueryService : IFamilyTreeQueryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyCacheService? _familyCache;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService? _currentUserService;
    private readonly IFamilyAccessService? _familyAccessService;

    public FamilyTreeQueryService(
        IUnitOfWork unitOfWork,
        IFamilyCacheService? familyCache,
        IMapper? mapper = null,
        ICurrentUserService? currentUserService = null,
        IFamilyAccessService? familyAccessService = null)
    {
        _unitOfWork = unitOfWork;
        _familyCache = familyCache;
        _mapper = mapper ?? new Mapper(new MapperConfiguration(configuration => configuration.AddProfile<MappingProfile>()));
        _currentUserService = currentUserService;
        _familyAccessService = familyAccessService;
    }

    public async Task<object> GetTreeAsync(Guid familyId, CancellationToken cancellationToken)
    {
        await EnsureFamilyAccessAsync(familyId, cancellationToken);

        string? cached = null;
        if (_familyCache != null)
        {
            try
            {
                cached = await _familyCache.GetTreeAsync(familyId, cancellationToken: cancellationToken, cacheScope: GetCacheScope());
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                cached = null;
            }
        }

        if (cached != null)
            return System.Text.Json.JsonDocument.Parse(cached).RootElement.Clone();

        var familyMembers = await _unitOfWork.Repository<Person>().GetQueryable()
            .Include(person => person.FamilyMemberships)
            .Where(p => p.FamilyId == familyId)
            .ToListAsync(cancellationToken);
        var visiblePersonIds = await GetVisiblePersonIdsAsync(familyMembers, cancellationToken);

        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(r => familyMembers.Select(m => m.Id).Contains(r.PersonId)
                     && familyMembers.Select(m => m.Id).Contains(r.RelatedPersonId)
                     && r.Category != RelationshipCategory.Legacy
                     && (!r.EndDate.HasValue || r.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var edges = relationships
            .Where(relationship => relationship.Category == RelationshipCategory.ParentChild)
            .Select(relationship => (ParentId: relationship.PersonId, ChildId: relationship.RelatedPersonId))
            .ToList();

        var childLookup = edges
            .GroupBy(edge => edge.ParentId)
            .ToDictionary(group => group.Key, group => group.Select(edge => edge.ChildId).Distinct().ToList());
        var memberLookup = familyMembers.ToDictionary(x => x.Id);
        var childIds = edges.Select(edge => edge.ChildId).ToHashSet();
        var roots = familyMembers.Where(x => !childIds.Contains(x.Id)).ToList();

        object BuildNode(Person person, HashSet<Guid> path)
        {
            var children = childLookup.TryGetValue(person.Id, out var childIds)
                ? childIds
                    .Where(id => memberLookup.ContainsKey(id) && !path.Contains(id))
                    .Select(id =>
                    {
                        var nextPath = new HashSet<Guid>(path) { person.Id };
                        return BuildNode(memberLookup[id], nextPath);
                    })
                    .ToList()
                : new List<object>();

            var canShowProfile = visiblePersonIds.Contains(person.Id) && !person.HideProfile;
            var personRelationships = new List<object>();
            if (canShowProfile)
            {
                personRelationships = relationships
                    .Where(r => r.PersonId == person.Id || (r.Category == RelationshipCategory.Sibling && r.RelatedPersonId == person.Id))
                    .Select(r => new
                    {
                        Relationship = r,
                        RelatedPersonId = r.PersonId == person.Id ? r.RelatedPersonId : r.PersonId
                    })
                    .Where(item => visiblePersonIds.Contains(item.RelatedPersonId) &&
                                memberLookup.TryGetValue(item.RelatedPersonId, out var related) &&
                                !related.HideProfile)
                    .Select(item => (object)new
                {
                    item.Relationship.RelationshipType,
                    item.Relationship.StartDate,
                    item.Relationship.EndDate,
                    RelatedPersonName = memberLookup.ContainsKey(item.RelatedPersonId)
                        ? $"{memberLookup[item.RelatedPersonId].FirstName} {memberLookup[item.RelatedPersonId].LastName}"
                        : null
                    })
                    .ToList();
            }

            return new
            {
                name = canShowProfile ? $"{person.FirstName} {person.LastName}" : "Private person",
                attributes = new 
                { 
                    personId = person.Id.ToString(),
                    gender = canShowProfile ? person.Gender.ToString() : Gender.Other.ToString(),
                    dateOfBirth = canShowProfile && !person.HideDateOfBirth ? person.DateOfBirth?.ToString("yyyy-MM-dd") : null,
                    dateOfDeath = canShowProfile ? person.DateOfDeath?.ToString("yyyy-MM-dd") : null,
                    displayName = canShowProfile ? person.DisplayName : "Private person",
                    phone = canShowProfile && !person.HidePhone ? person.Phone ?? "" : "",
                    email = canShowProfile && !person.HideEmail ? person.Email ?? "" : "",
                    profileImage = canShowProfile ? person.ProfileImage ?? "" : "",
                    relationships = personRelationships
                },
                children
            };
        }

        if (roots.Count == 0 && familyMembers.Count > 0)
            roots = familyMembers.Take(1).ToList();

        var tree = roots.Select(root => BuildNode(root, new HashSet<Guid>())).ToList();

        var marriages = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage => marriage.FamilyId == familyId &&
                               (!marriage.EndDate.HasValue || marriage.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);
        var relationshipOutput = relationships
            .Where(relationship => visiblePersonIds.Contains(relationship.PersonId) &&
                                   visiblePersonIds.Contains(relationship.RelatedPersonId) &&
                                   !memberLookup[relationship.PersonId].HideProfile &&
                                   !memberLookup[relationship.RelatedPersonId].HideProfile)
            .Select(relationship => (object)new
            {
                relationship.Id,
                relationship.PersonId,
                relationship.RelatedPersonId,
                relationship.StartDate,
                relationship.EndDate,
                RelationshipType = relationship.RelationshipType.ToString()
            })
            .Concat(marriages
                .Where(marriage => visiblePersonIds.Contains(marriage.Person1Id) &&
                                   visiblePersonIds.Contains(marriage.Person2Id) &&
                                   !memberLookup[marriage.Person1Id].HideProfile &&
                                   !memberLookup[marriage.Person2Id].HideProfile)
                .Select(marriage => (object)new
            {
                marriage.Id,
                PersonId = marriage.Person1Id,
                RelatedPersonId = marriage.Person2Id,
                StartDate = marriage.MarriageDate,
                marriage.EndDate,
                RelationshipType = "Spouse"
            }));

        var result = new
        {
            familyId,
            nodes = tree,
            relationships = relationshipOutput
        };

        if (_familyCache != null)
        {
            try
            {
                await _familyCache.SetTreeAsync(familyId, System.Text.Json.JsonSerializer.Serialize(result), cancellationToken: cancellationToken, cacheScope: GetCacheScope());
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
            }
        }

        return result;
    }

    public async Task<object> GetPersonTreeAsync(Guid personId, string direction, int generations, CancellationToken cancellationToken)
    {
        var normalizedDirection = direction.ToLowerInvariant();
        if (normalizedDirection is not ("ancestors" or "descendants" or "both"))
            throw new ArgumentException("Direction must be ancestors, descendants, or both.", nameof(direction));

        var depth = Math.Clamp(generations, 1, 10);
        var root = await _unitOfWork.Repository<Person>().GetByIdAsync(personId);
        if (root == null) return new { rootPersonId = personId, generationDepth = depth, nodes = Array.Empty<object>(), edges = Array.Empty<object>(), hasMoreAncestors = false, hasMoreDescendants = false };

        await EnsureFamilyAccessAsync(root.FamilyId, cancellationToken);
        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .Include(person => person.FamilyMemberships)
            .Where(person => person.FamilyId == root.FamilyId)
            .ToDictionaryAsync(person => person.Id, cancellationToken);
        var visiblePersonIds = await GetVisiblePersonIdsAsync(people.Values, cancellationToken);
        if (!visiblePersonIds.Contains(root.Id))
            throw new KeyNotFoundException($"Person with ID {personId} was not found.");

        people = people.Where(item => visiblePersonIds.Contains(item.Key))
            .ToDictionary(item => item.Key, item => item.Value);
        var personIds = people.Keys.ToHashSet();
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(relationship => personIds.Contains(relationship.PersonId) && personIds.Contains(relationship.RelatedPersonId) &&
                                   (!relationship.EndDate.HasValue || relationship.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var parentEdges = relationships
            .Where(relationship => relationship.Category == RelationshipCategory.ParentChild)
            .Select(relationship => (Parent: relationship.PersonId, Child: relationship.RelatedPersonId, relationship.Id))
            .ToList();
        var marriages = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage => marriage.FamilyId == root.FamilyId &&
                               personIds.Contains(marriage.Person1Id) &&
                               personIds.Contains(marriage.Person2Id) &&
                               (!marriage.EndDate.HasValue || marriage.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);
        var spouseEdges = marriages
            .Select(marriage => (From: marriage.Person1Id, To: marriage.Person2Id, marriage.Id))
            .ToList();

        var levels = new Dictionary<Guid, int> { [root.Id] = 0 };
        var frontier = new[] { root.Id };
        for (var level = 1; level <= depth && frontier.Length > 0; level++)
        {
            var next = new HashSet<Guid>();
            foreach (var edge in parentEdges)
            {
                if (normalizedDirection is "ancestors" or "both")
                {
                    if (frontier.Contains(edge.Child) && !levels.ContainsKey(edge.Parent)) next.Add(edge.Parent);
                }
                if (normalizedDirection is "descendants" or "both")
                {
                    if (frontier.Contains(edge.Parent) && !levels.ContainsKey(edge.Child)) next.Add(edge.Child);
                }
            }
            if (normalizedDirection == "both")
                foreach (var edge in spouseEdges)
                {
                    if (frontier.Contains(edge.From) && !levels.ContainsKey(edge.To)) next.Add(edge.To);
                    if (frontier.Contains(edge.To) && !levels.ContainsKey(edge.From)) next.Add(edge.From);
                }
            foreach (var id in next) levels[id] = level;
            frontier = next.ToArray();
        }

        var included = levels.Keys.ToHashSet();
        var outputEdges = parentEdges
            .Where(edge => included.Contains(edge.Parent) && included.Contains(edge.Child))
            .Select(edge => new { id = edge.Id, fromPersonId = edge.Parent, toPersonId = edge.Child, relationshipType = "Parent" })
            .Concat(spouseEdges.Where(edge => included.Contains(edge.From) && included.Contains(edge.To)).Select(edge => new { id = edge.Id, fromPersonId = edge.From, toPersonId = edge.To, relationshipType = "Spouse" }))
            .ToList();
        var hasMoreAncestors = normalizedDirection is "ancestors" or "both" && parentEdges.Any(edge => levels.ContainsKey(edge.Child) && !included.Contains(edge.Parent) && levels[edge.Child] == depth);
        var hasMoreDescendants = normalizedDirection is "descendants" or "both" && parentEdges.Any(edge => levels.ContainsKey(edge.Parent) && !included.Contains(edge.Child) && levels[edge.Parent] == depth);
        var result = new
        {
            familyId = root.FamilyId,
            focusPersonId = root.Id,
            rootPersonId = root.Id,
            generationDepth = depth,
            nodes = levels.OrderBy(item => item.Value).ThenBy(item => item.Key).Select(item => new { generation = item.Value, person = MapPersonForViewer(people[item.Key]) }),
            edges = outputEdges,
            hasMoreAncestors,
            hasMoreDescendants
        };

        if (_familyCache != null)
        {
            try
            {
                await _familyCache.SetTreeAsync(root.FamilyId, System.Text.Json.JsonSerializer.Serialize(result), root.Id, normalizedDirection, depth, cancellationToken, GetCacheScope());
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
            }
        }

        return result;
    }

    private async Task EnsureFamilyAccessAsync(Guid familyId, CancellationToken cancellationToken)
    {
        if (_familyAccessService == null ||
            !Guid.TryParse(_currentUserService?.UserId, out var userId))
            return;

        var accessLevel = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        if (!accessLevel.HasValue)
            throw new KeyNotFoundException($"Family with ID {familyId} was not found.");
    }

    private async Task<HashSet<Guid>> GetVisiblePersonIdsAsync(IEnumerable<Person> people, CancellationToken cancellationToken)
    {
        var personList = people.ToList();
        if (_familyAccessService == null ||
            !Guid.TryParse(_currentUserService?.UserId, out var userId))
            return personList.Select(person => person.Id).ToHashSet();

        var visiblePersonIds = new HashSet<Guid>();
        foreach (var person in personList)
        {
            var familyIds = person.FamilyMemberships
                .Where(membership => !membership.IsDeleted)
                .Select(membership => membership.FamilyId)
                .Append(person.FamilyId)
                .Distinct();
            var accessLevels = new List<FamilyAccessLevel>();
            foreach (var familyId in familyIds)
            {
                var accessLevel = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
                if (accessLevel.HasValue)
                    accessLevels.Add(accessLevel.Value);
            }

            if (accessLevels.Count > 0 && CanViewPerson(person.Visibility, accessLevels.Min()))
                visiblePersonIds.Add(person.Id);
        }

        return visiblePersonIds;
    }

    private static bool CanViewPerson(PersonVisibility visibility, FamilyAccessLevel accessLevel) =>
        visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => accessLevel <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => accessLevel <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => accessLevel <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };

    private PersonDto MapPersonForViewer(Person person)
    {
        var result = _mapper.Map<PersonDto>(person);
        if (person.HideProfile)
        {
            result.FirstName = "Private person";
            result.MiddleName = null;
            result.LastName = string.Empty;
            result.DisplayName = "Private person";
            result.Gender = Gender.Other;
            result.BirthFamilyId = null;
            result.OriginalFamilyId = null;
            result.LineageFamilyId = null;
            result.DateOfBirth = null;
            result.Age = null;
            result.PlaceOfBirth = null;
            result.DateOfDeath = null;
            result.PlaceOfDeath = null;
            result.Biography = null;
            result.Occupation = null;
            result.Education = null;
            result.Photo = null;
            result.ProfileImage = null;
            result.Email = null;
            result.Phone = null;
            result.Notes = null;
            result.Names.Clear();
            result.FamilyMemberships.Clear();
            return result;
        }

        if (person.HideDateOfBirth)
        {
            result.DateOfBirth = null;
            result.Age = null;
        }
        if (person.HideEmail)
            result.Email = null;
        if (person.HidePhone)
            result.Phone = null;
        return result;
    }

    private string GetCacheScope() =>
        Guid.TryParse(_currentUserService?.UserId, out var userId)
            ? userId.ToString("N")
            : "anonymous";
}

public class GetAncestorsQueryHandler : IRequestHandler<GetAncestorsQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAncestorsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(GetAncestorsQuery request, CancellationToken cancellationToken)
    {
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(r => r.Category == RelationshipCategory.ParentChild &&
                        (!r.EndDate.HasValue || r.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var personLookup = await _unitOfWork.Repository<Person>().GetQueryable().ToDictionaryAsync(x => x.Id, cancellationToken);

        var ancestors = new List<Person>();
        var visited = new HashSet<Guid> { request.PersonId };
        var queue = new Queue<Guid>();
        queue.Enqueue(request.PersonId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var directParents = relationships.Where(r => r.RelatedPersonId == current).Select(r => r.PersonId).Distinct();
            foreach (var parentId in directParents)
            {
                if (!visited.Add(parentId) || !personLookup.TryGetValue(parentId, out var parent))
                {
                    continue;
                }

                ancestors.Add(parent);
                queue.Enqueue(parentId);
            }
        }

        return _mapper.Map<IEnumerable<PersonDto>>(ancestors);
    }
}

public class GetAncestorGenerationsQueryHandler : IRequestHandler<GetAncestorGenerationsQuery, IEnumerable<AncestorGenerationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAncestorGenerationsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AncestorGenerationDto>> Handle(GetAncestorGenerationsQuery request, CancellationToken cancellationToken)
    {
        var maxGenerations = request.MaxGenerations <= 0 ? 5 : Math.Min(request.MaxGenerations, 20);
        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .ToDictionaryAsync(person => person.Id, cancellationToken);
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(relationship => relationship.Category == RelationshipCategory.ParentChild &&
                                   (!relationship.EndDate.HasValue || relationship.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var generations = new Dictionary<int, List<Person>>();
        var visited = new HashSet<Guid> { request.PersonId };
        var frontier = new[] { request.PersonId };

        for (var generation = 1; generation <= maxGenerations && frontier.Length > 0; generation++)
        {
            var parentIds = relationships
                .Where(relationship => frontier.Contains(relationship.RelatedPersonId))
                .Select(relationship => relationship.PersonId)
                .Where(parentId => visited.Add(parentId) && people.ContainsKey(parentId))
                .Distinct()
                .ToArray();

            if (parentIds.Length == 0)
                break;

            generations[generation] = parentIds.Select(parentId => people[parentId]).ToList();
            frontier = parentIds;
        }

        return generations.Select(generation => new AncestorGenerationDto
        {
            Generation = generation.Key,
            Persons = _mapper.Map<IEnumerable<PersonDto>>(generation.Value)
        });
    }
}

public class GetFamilyHierarchyQueryHandler : IRequestHandler<GetFamilyHierarchyQuery, object>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetFamilyHierarchyQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<object> Handle(GetFamilyHierarchyQuery request, CancellationToken cancellationToken)
    {
        var members = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(x => x.FamilyId == request.FamilyId)
            .ToListAsync(cancellationToken);

        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(x => members.Select(m => m.Id).Contains(x.PersonId) &&
                        members.Select(m => m.Id).Contains(x.RelatedPersonId) &&
                        x.Category != RelationshipCategory.Legacy &&
                        (!x.EndDate.HasValue || x.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        return new
        {
            request.FamilyId,
            totalMembers = members.Count,
            byGender = members.GroupBy(x => x.Gender).ToDictionary(g => g.Key.ToString(), g => g.Count()),
            aliveMembers = members.Count(x => x.IsAlive),
            relationshipCount = relationships.Count
        };
    }
}

public class GetDescendantsQueryHandler : IRequestHandler<GetDescendantsQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetDescendantsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(GetDescendantsQuery request, CancellationToken cancellationToken)
    {
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(r => r.Category == RelationshipCategory.ParentChild &&
                        (!r.EndDate.HasValue || r.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var personLookup = await _unitOfWork.Repository<Person>().GetQueryable().ToDictionaryAsync(x => x.Id, cancellationToken);

        var descendants = new List<Person>();
        var visited = new HashSet<Guid> { request.PersonId };
        var queue = new Queue<Guid>();
        queue.Enqueue(request.PersonId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var children = relationships.Where(r => r.PersonId == current).Select(r => r.RelatedPersonId).Distinct();
            foreach (var childId in children)
            {
                if (!visited.Add(childId) || !personLookup.TryGetValue(childId, out var child))
                {
                    continue;
                }

                descendants.Add(child);
                queue.Enqueue(childId);
            }
        }

        return _mapper.Map<IEnumerable<PersonDto>>(descendants);
    }
}

public class GetDescendantGenerationsQueryHandler : IRequestHandler<GetDescendantGenerationsQuery, IEnumerable<AncestorGenerationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetDescendantGenerationsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AncestorGenerationDto>> Handle(GetDescendantGenerationsQuery request, CancellationToken cancellationToken)
    {
        var maxGenerations = request.MaxGenerations <= 0 ? 5 : Math.Min(request.MaxGenerations, 20);
        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .ToDictionaryAsync(person => person.Id, cancellationToken);
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(relationship => relationship.Category == RelationshipCategory.ParentChild &&
                                   (!relationship.EndDate.HasValue || relationship.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var generations = new Dictionary<int, List<Person>>();
        var visited = new HashSet<Guid> { request.PersonId };
        var frontier = new[] { request.PersonId };

        for (var generation = 1; generation <= maxGenerations && frontier.Length > 0; generation++)
        {
            var childIds = relationships
                .Where(relationship => frontier.Contains(relationship.PersonId))
                .Select(relationship => relationship.RelatedPersonId)
                .Where(childId => visited.Add(childId) && people.ContainsKey(childId))
                .Distinct()
                .ToArray();

            if (childIds.Length == 0)
                break;

            generations[generation] = childIds.Select(childId => people[childId]).ToList();
            frontier = childIds;
        }

        return generations.Select(generation => new AncestorGenerationDto
        {
            Generation = generation.Key,
            Persons = _mapper.Map<IEnumerable<PersonDto>>(generation.Value)
        });
    }
}

public class GetFamilyNetworkQueryHandler : IRequestHandler<GetFamilyNetworkQuery, IEnumerable<AncestorGenerationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamilyNetworkQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AncestorGenerationDto>> Handle(GetFamilyNetworkQuery request, CancellationToken cancellationToken)
    {
        var maxDepth = Math.Clamp(request.MaxDepth, 1, 10);
        var root = await _unitOfWork.Repository<Person>().GetByIdAsync(request.PersonId);
        if (root == null) return Array.Empty<AncestorGenerationDto>();

        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(person => person.FamilyId == root.FamilyId)
            .ToDictionaryAsync(person => person.Id, cancellationToken);
        var personIds = people.Keys.ToHashSet();
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(relationship => personIds.Contains(relationship.PersonId) && personIds.Contains(relationship.RelatedPersonId) &&
                                   relationship.Category != RelationshipCategory.Legacy &&
                                   (!relationship.EndDate.HasValue || relationship.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var neighbors = personIds.ToDictionary(id => id, _ => new HashSet<Guid>());
        foreach (var relationship in relationships)
        {
            neighbors[relationship.PersonId].Add(relationship.RelatedPersonId);
            neighbors[relationship.RelatedPersonId].Add(relationship.PersonId);
        }
        var marriages = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage => marriage.FamilyId == root.FamilyId &&
                               personIds.Contains(marriage.Person1Id) &&
                               personIds.Contains(marriage.Person2Id) &&
                               (!marriage.EndDate.HasValue || marriage.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);
        foreach (var marriage in marriages)
        {
            neighbors[marriage.Person1Id].Add(marriage.Person2Id);
            neighbors[marriage.Person2Id].Add(marriage.Person1Id);
        }

        var visited = new HashSet<Guid> { root.Id };
        var frontier = new[] { root.Id };
        var result = new List<AncestorGenerationDto>();
        for (var depth = 1; depth <= maxDepth && frontier.Length > 0; depth++)
        {
            var next = frontier.SelectMany(id => neighbors[id]).Where(visited.Add).ToArray();
            if (next.Length == 0) break;
            result.Add(new AncestorGenerationDto { Generation = depth, Persons = _mapper.Map<IEnumerable<PersonDto>>(next.Select(id => people[id])) });
            frontier = next;
        }
        return result;
    }
}

public class GetSiblingsQueryHandler : IRequestHandler<GetSiblingsQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetSiblingsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(GetSiblingsQuery request, CancellationToken cancellationToken)
    {
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(r => r.Category == RelationshipCategory.ParentChild &&
                        (!r.EndDate.HasValue || r.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var parentIds = relationships
            .Where(r => r.RelatedPersonId == request.PersonId)
            .Select(r => r.PersonId)
            .Distinct()
            .ToHashSet();

        var siblingIds = relationships
            .Where(r => parentIds.Contains(r.PersonId) && r.RelatedPersonId != request.PersonId)
            .Select(r => r.RelatedPersonId)
            .Distinct();

        var explicitSiblingIds = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(relationship => relationship.Category == RelationshipCategory.Sibling &&
                                   (relationship.PersonId == request.PersonId || relationship.RelatedPersonId == request.PersonId))
            .Select(relationship => relationship.PersonId == request.PersonId
                ? relationship.RelatedPersonId
                : relationship.PersonId)
            .ToListAsync(cancellationToken);
        siblingIds = siblingIds.Union(explicitSiblingIds);

        var siblings = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(p => siblingIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<PersonDto>>(siblings);
    }
}

public class GetCousinQueryHandler : IRequestHandler<GetCousinQuery, IEnumerable<PersonDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetCousinQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PersonDto>> Handle(GetCousinQuery request, CancellationToken cancellationToken)
    {
        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(r => r.Category != RelationshipCategory.Legacy &&
                        (!r.EndDate.HasValue || r.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);

        var parentEdges = relationships
            .Where(r => r.Category == RelationshipCategory.ParentChild)
            .Select(r => (ParentId: r.PersonId, ChildId: r.RelatedPersonId))
            .ToList();
        var parentIds = parentEdges
            .Where(edge => edge.ChildId == request.PersonId)
            .Select(edge => edge.ParentId)
            .ToHashSet();

        var auntAndUncleIds = new HashSet<Guid>();
        foreach (var parentId in parentIds)
        {
            var grandparentIds = parentEdges
                .Where(edge => edge.ChildId == parentId)
                .Select(edge => edge.ParentId)
                .ToHashSet();

            auntAndUncleIds.UnionWith(parentEdges
                .Where(edge => grandparentIds.Contains(edge.ParentId) && edge.ChildId != parentId)
                .Select(edge => edge.ChildId));

            auntAndUncleIds.UnionWith(relationships
                .Where(r => r.Category == RelationshipCategory.Sibling &&
                            (r.PersonId == parentId || r.RelatedPersonId == parentId))
                .Select(r => r.PersonId == parentId ? r.RelatedPersonId : r.PersonId));
        }

        var ownSiblingIds = parentEdges
            .Where(edge => parentIds.Contains(edge.ParentId) && edge.ChildId != request.PersonId)
            .Select(edge => edge.ChildId)
            .ToHashSet();
        foreach (var relationship in relationships.Where(r =>
                     r.Category == RelationshipCategory.Sibling &&
                     (r.PersonId == request.PersonId || r.RelatedPersonId == request.PersonId)))
        {
            ownSiblingIds.Add(relationship.PersonId == request.PersonId
                ? relationship.RelatedPersonId
                : relationship.PersonId);
        }

        var cousinIds = parentEdges
            .Where(edge => auntAndUncleIds.Contains(edge.ParentId) &&
                           edge.ChildId != request.PersonId &&
                           !ownSiblingIds.Contains(edge.ChildId))
            .Select(edge => edge.ChildId)
            .Distinct()
            .ToHashSet();

        var cousins = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(p => cousinIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<PersonDto>>(cousins);
    }

}

// Address Query Handlers
public class GetAddressesByPersonQueryHandler : IRequestHandler<GetAddressesByPersonQuery, IEnumerable<AddressDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAddressesByPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AddressDto>> Handle(GetAddressesByPersonQuery request, CancellationToken cancellationToken)
    {
        var addresses = _unitOfWork.Repository<Address>().GetQueryable()
            .Where(a => a.PersonId == request.PersonId)
            .ToList();

        return _mapper.Map<IEnumerable<AddressDto>>(addresses);
    }
}

// Document Query Handlers
public class GetDocumentsByPersonQueryHandler : IRequestHandler<GetDocumentsByPersonQuery, IEnumerable<DocumentDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetDocumentsByPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<DocumentDto>> Handle(GetDocumentsByPersonQuery request, CancellationToken cancellationToken)
    {
        var documents = await _unitOfWork.Repository<Document>().GetQueryable()
            .Where(d => d.PersonId == request.PersonId)
            .OrderByDescending(d => d.UploadedDate)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<DocumentDto>>(documents);
    }
}

public class GetDocumentByIdQueryHandler : IRequestHandler<GetDocumentByIdQuery, DocumentDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetDocumentByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<DocumentDto?> Handle(GetDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        var document = await _unitOfWork.Repository<Document>().GetByIdAsync(request.Id);
        return document == null ? null : _mapper.Map<DocumentDto>(document);
    }
}

public class GetDocumentVersionsQueryHandler : IRequestHandler<GetDocumentVersionsQuery, IEnumerable<DocumentDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetDocumentVersionsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<DocumentDto>> Handle(GetDocumentVersionsQuery request, CancellationToken cancellationToken)
    {
        var document = await _unitOfWork.Repository<Document>().GetByIdAsync(request.DocumentId);
        if (document == null)
            return Array.Empty<DocumentDto>();

        var groupId = document.DocumentGroupId == Guid.Empty ? document.Id : document.DocumentGroupId;
        var versions = await _unitOfWork.Repository<Document>().GetQueryable()
            .Where(item => (item.DocumentGroupId == groupId || item.Id == groupId) && !item.IsDeleted)
            .OrderByDescending(item => item.VersionNumber)
            .ThenByDescending(item => item.UploadedDate)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<DocumentDto>>(versions);
    }
}

public class GetAllDocumentsQueryHandler : IRequestHandler<GetAllDocumentsQuery, IEnumerable<DocumentDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAllDocumentsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<DocumentDto>> Handle(GetAllDocumentsQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<Document>().GetQueryable();

        if (request.PersonId.HasValue)
        {
            query = query.Where(x => x.PersonId == request.PersonId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query = query.Where(x => x.DocumentName.Contains(request.Search) || x.DocumentType.Contains(request.Search));
        }

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 100);

        var documents = await query
            .OrderByDescending(x => x.UploadedDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<DocumentDto>>(documents);
    }
}

public class GetDashboardMetricsQueryHandler : IRequestHandler<GetDashboardMetricsQuery, DashboardMetricsDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService? _currentUserService;
    private readonly IFamilyAccessService? _familyAccessService;

    public GetDashboardMetricsQueryHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService? currentUserService = null,
        IFamilyAccessService? familyAccessService = null)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _familyAccessService = familyAccessService;
    }

    public async Task<DashboardMetricsDto> Handle(GetDashboardMetricsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var allFamilyIds = await _unitOfWork.Repository<Family>().GetQueryable()
            .Select(family => family.Id)
            .ToListAsync(cancellationToken);
        var familyIds = allFamilyIds.ToHashSet();
        var enforceAccess = _currentUserService != null && _familyAccessService != null;
        var isAdmin = _currentUserService?.IsPlatformAdmin == true;
        if (enforceAccess && !isAdmin)
        {
            if (!Guid.TryParse(_currentUserService!.UserId, out var userId))
                return new DashboardMetricsDto();

            familyIds.Clear();
            foreach (var familyId in allFamilyIds)
            {
                if (await _familyAccessService!.GetAccessLevelAsync(familyId, userId, cancellationToken) is not null)
                    familyIds.Add(familyId);
            }
        }

        var allPersons = await _unitOfWork.Repository<Person>().GetQueryable()
            .Include(person => person.FamilyMemberships)
            .ToListAsync(cancellationToken);
        var persons = new List<Person>();
        if (!enforceAccess || isAdmin)
        {
            persons = allPersons.Where(person => isAdmin ||
                familyIds.Contains(person.FamilyId) ||
                person.FamilyMemberships.Any(membership => !membership.IsDeleted && familyIds.Contains(membership.FamilyId)))
                .Where(person => isAdmin || !person.HideProfile)
                .ToList();
        }
        else if (Guid.TryParse(_currentUserService!.UserId, out var viewerId))
        {
            foreach (var person in allPersons)
            {
                if (person.HideProfile)
                    continue;

                var personFamilyIds = person.FamilyMemberships
                    .Where(membership => !membership.IsDeleted)
                    .Select(membership => membership.FamilyId)
                    .Append(person.FamilyId)
                    .Distinct();
                var accessLevels = new List<FamilyAccessLevel>();
                foreach (var familyId in personFamilyIds)
                {
                    if (!familyIds.Contains(familyId))
                        continue;
                    var accessLevel = await _familyAccessService!.GetAccessLevelAsync(familyId, viewerId, cancellationToken);
                    if (accessLevel.HasValue)
                        accessLevels.Add(accessLevel.Value);
                }

                if (accessLevels.Count > 0 && CanViewPerson(person.Visibility, accessLevels.Min()))
                    persons.Add(person);
            }
        }

        var familyCount = familyIds.Count;

        if (!persons.Any())
        {
            return new DashboardMetricsDto { Families = familyCount };
        }

        var alivePeople = persons.Where(x => x.IsAlive).ToList();
        var personIds = persons.Select(x => x.Id).ToHashSet();

        var relationships = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .Where(x => personIds.Contains(x.PersonId) && personIds.Contains(x.RelatedPersonId) &&
                        (!x.EndDate.HasValue || x.EndDate > DateTime.UtcNow))
            .ToListAsync(cancellationToken);
        var allLocations = await _unitOfWork.Repository<Location>().GetQueryable()
            .Where(location => familyIds.Contains(location.FamilyId))
            .ToListAsync(cancellationToken);
        var hiddenAddressPersonIds = persons.Where(person => person.HideAddress).Select(person => person.Id).ToHashSet();
        allLocations = allLocations.Where(location => !hiddenAddressPersonIds.Contains(location.PersonId ?? Guid.Empty)).ToList();
        var locations = allLocations.Where(location => location.Latitude.HasValue && location.Longitude.HasValue).ToList();
        var generations = CalculateDashboardGenerations(persons, relationships);

        var upcomingBirthdays = alivePeople
            .Where(x => x.DateOfBirth.HasValue && !x.HideDateOfBirth)
            .Select(x => new
            {
                Date = x.DateOfBirth!.Value,
                DaysAway = DaysUntil(x.DateOfBirth!.Value, now)
            })
            .Where(x => x.DaysAway <= 14)
            .OrderBy(x => x.DaysAway)
            .ToList();

        var upcomingWeddingAnniversaries = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage => familyIds.Contains(marriage.FamilyId) &&
                               personIds.Contains(marriage.Person1Id) &&
                               personIds.Contains(marriage.Person2Id) &&
                               marriage.MarriageDate.HasValue)
            .Select(marriage => new { Date = marriage.MarriageDate!.Value })
            .ToListAsync(cancellationToken);
        var upcomingWeddingAnniversaryDates = upcomingWeddingAnniversaries
            .Select(x => new
            {
                x.Date,
                DaysAway = DaysUntil(x.Date, now)
            })
            .Where(x => x.DaysAway <= 30)
            .OrderBy(x => x.DaysAway)
            .ToList();

        var nextOutingDate = GetNextSaturday(now).AddDays(14);
        var nextFunctionDate = upcomingWeddingAnniversaryDates.FirstOrDefault()?.Date ?? upcomingBirthdays.FirstOrDefault()?.Date;

        return new DashboardMetricsDto
        {
            Birthday = new DashboardMetricDto
            {
                Date = upcomingBirthdays.FirstOrDefault()?.Date,
                Count = upcomingBirthdays.Count
            },
            Wedding = new DashboardMetricDto
            {
                Date = upcomingWeddingAnniversaryDates.FirstOrDefault()?.Date,
                Count = upcomingWeddingAnniversaryDates.Count
            },
            Outing = new DashboardMetricDto
            {
                Date = nextOutingDate,
                Count = alivePeople.Count
            },
            Functions = new DashboardMetricDto
            {
                Date = nextFunctionDate,
                Count = upcomingBirthdays.Count + upcomingWeddingAnniversaries.Count
            },
            TotalFamilyMembers = persons.Count,
            LivingMembers = alivePeople.Count,
            DeceasedMembers = persons.Count - alivePeople.Count,
            Generations = generations.Values.DefaultIfEmpty(0).Max() + 1,
            Countries = allLocations.Where(location => !string.IsNullOrWhiteSpace(location.Country)).Select(location => location.Country!).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            Cities = allLocations.Where(location => !string.IsNullOrWhiteSpace(location.City)).Select(location => location.City!).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            Families = familyCount,
            MembersByGeneration = generations
                .GroupBy(item => item.Value)
                .OrderBy(group => group.Key)
                .Select(group => new DashboardBucketDto { Label = group.Key.ToString(), Count = group.Count() }),
            MembersByGender = persons
                .GroupBy(person => person.Gender.ToString())
                .OrderBy(group => group.Key)
                .Select(group => new DashboardBucketDto { Label = group.Key, Count = group.Count() }),
            MembersByCountry = allLocations
                .Where(location => !string.IsNullOrWhiteSpace(location.Country))
                .GroupBy(location => location.Country!)
                .Select(group => new DashboardBucketDto { Label = group.Key, Count = group.Select(location => location.PersonId).Distinct().Count() })
                .OrderByDescending(bucket => bucket.Count),
            MembersByCity = allLocations
                .Where(location => !string.IsNullOrWhiteSpace(location.City))
                .GroupBy(location => location.City!)
                .Select(group => new DashboardBucketDto { Label = group.Key, Count = group.Select(location => location.PersonId).Distinct().Count() })
                .OrderByDescending(bucket => bucket.Count),
            BirthsByYear = persons
                .Where(person => person.DateOfBirth.HasValue)
                .GroupBy(person => person.DateOfBirth!.Value.Year)
                .OrderBy(group => group.Key)
                .Select(group => new DashboardBucketDto { Label = group.Key.ToString(), Count = group.Count() }),
            DeathsByYear = persons
                .Where(person => person.DateOfDeath.HasValue)
                .GroupBy(person => person.DateOfDeath!.Value.Year)
                .OrderBy(group => group.Key)
                .Select(group => new DashboardBucketDto { Label = group.Key.ToString(), Count = group.Count() }),
            FamilyGrowth = persons
                .GroupBy(person => person.CreatedDate.Year)
                .OrderBy(group => group.Key)
                .Select(group => new DashboardBucketDto { Label = group.Key.ToString(), Count = group.Count() }),
            MigrationMap = locations
                .GroupBy(location => new { location.LocationName, location.LocationType, location.Latitude, location.Longitude })
                .Select(group => new DashboardLocationDto
                {
                    LocationName = group.Key.LocationName,
                    LocationType = group.Key.LocationType,
                    Latitude = group.Key.Latitude!.Value,
                    Longitude = group.Key.Longitude!.Value,
                    Count = group.Count()
                })
                .OrderBy(point => point.LocationName)
        };
    }

    private static Dictionary<Guid, int> CalculateDashboardGenerations(
        IReadOnlyCollection<Person> persons,
        IReadOnlyCollection<Relationship> relationships)
    {
        var personIds = persons.Select(person => person.Id).ToHashSet();
        var childrenByParent = new Dictionary<Guid, List<Guid>>();
        var childrenWithParents = new HashSet<Guid>();

        foreach (var relationship in relationships)
        {
            Guid parentId;
            Guid childId;
            if (relationship.Category != RelationshipCategory.ParentChild)
                continue;

            parentId = relationship.PersonId;
            childId = relationship.RelatedPersonId;

            if (!personIds.Contains(parentId) || !personIds.Contains(childId))
                continue;
            if (!childrenByParent.TryGetValue(parentId, out var children))
            {
                children = new List<Guid>();
                childrenByParent[parentId] = children;
            }
            children.Add(childId);
            childrenWithParents.Add(childId);
        }

        var generations = personIds.ToDictionary(id => id, _ => 0);
        var queue = new Queue<Guid>(personIds.Where(id => !childrenWithParents.Contains(id)));
        var visited = new HashSet<Guid>(queue);
        while (queue.Count > 0)
        {
            var parentId = queue.Dequeue();
            if (!childrenByParent.TryGetValue(parentId, out var children))
                continue;
            foreach (var childId in children.Distinct())
            {
                generations[childId] = generations[parentId] + 1;
                if (visited.Add(childId))
                    queue.Enqueue(childId);
            }

        }

        return generations;
    }

    private static bool CanViewPerson(PersonVisibility visibility, FamilyAccessLevel accessLevel) =>
        visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => accessLevel <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => accessLevel <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => accessLevel <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };

    private static int DaysUntil(DateTime sourceDate, DateTime now)
    {
        var target = new DateTime(now.Year, sourceDate.Month, sourceDate.Day, 0, 0, 0, DateTimeKind.Utc);
        if (target < now.Date)
        {
            target = target.AddYears(1);
        }

        return (target - now.Date).Days;
    }

    private static DateTime GetNextSaturday(DateTime now)
    {
        var delta = ((int)DayOfWeek.Saturday - (int)now.DayOfWeek + 7) % 7;
        return now.Date.AddDays(delta);
    }
}

// Family Event Query Handlers
public class GetFamilyEventByIdQueryHandler : IRequestHandler<GetFamilyEventByIdQuery, FamilyEventDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamilyEventByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<FamilyEventDto?> Handle(GetFamilyEventByIdQuery request, CancellationToken cancellationToken)
    {
        var familyEvent = await _unitOfWork.Repository<FamilyEvent>().GetQueryable()
            .Include(eventItem => eventItem.LocationEntity)
            .Include(eventItem => eventItem.Person)
            .FirstOrDefaultAsync(eventItem => eventItem.Id == request.Id, cancellationToken);
        return _mapper.Map<FamilyEventDto?>(familyEvent);
    }
}

public class GetEventsByFamilyQueryHandler : IRequestHandler<GetEventsByFamilyQuery, IEnumerable<FamilyEventDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetEventsByFamilyQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilyEventDto>> Handle(GetEventsByFamilyQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<FamilyEvent>().GetQueryable()
            .Where(x => x.FamilyId == request.FamilyId && !x.IsDeleted);

        if (!string.IsNullOrEmpty(request.SortBy))
        {
            query = request.SortBy.ToLower() switch
            {
                "eventdate" => request.Descending
                    ? query.OrderByDescending(x => x.EventDate)
                    : query.OrderBy(x => x.EventDate),
                _ => request.Descending
                    ? query.OrderByDescending(x => x.CreatedDate)
                    : query.OrderBy(x => x.CreatedDate)
            };
        }
        else
        {
            query = query.OrderByDescending(x => x.EventDate);
        }

        var events = await query
            .Include(eventItem => eventItem.LocationEntity)
            .Include(eventItem => eventItem.Person)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<FamilyEventDto>>(events);
    }
}

public class GetEventsByPersonQueryHandler : IRequestHandler<GetEventsByPersonQuery, IEnumerable<FamilyEventDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetEventsByPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilyEventDto>> Handle(GetEventsByPersonQuery request, CancellationToken cancellationToken)
    {
        var events = await _unitOfWork.Repository<FamilyEvent>().GetQueryable()
            .Where(x => x.PersonId == request.PersonId && !x.IsDeleted)
            .OrderByDescending(x => x.EventDate)
            .Include(eventItem => eventItem.LocationEntity)
            .Include(eventItem => eventItem.Person)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<FamilyEventDto>>(events);
    }
}

public class GetEventsByTypeQueryHandler : IRequestHandler<GetEventsByTypeQuery, IEnumerable<FamilyEventDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetEventsByTypeQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilyEventDto>> Handle(GetEventsByTypeQuery request, CancellationToken cancellationToken)
    {
        var events = await _unitOfWork.Repository<FamilyEvent>().GetQueryable()
            .Where(x => x.FamilyId == request.FamilyId && x.EventType == request.EventType && !x.IsDeleted)
            .OrderByDescending(x => x.EventDate)
            .Include(eventItem => eventItem.LocationEntity)
            .Include(eventItem => eventItem.Person)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<FamilyEventDto>>(events);
    }
}

public class GetEventTimelineQueryHandler : IRequestHandler<GetEventTimelineQuery, IEnumerable<FamilyEventDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetEventTimelineQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilyEventDto>> Handle(GetEventTimelineQuery request, CancellationToken cancellationToken)
    {
        var events = await _unitOfWork.Repository<FamilyEvent>().GetQueryable()
            .Where(x => x.FamilyId == request.FamilyId && !x.IsDeleted)
            .OrderBy(x => x.EventDate)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Include(eventItem => eventItem.LocationEntity)
            .Include(eventItem => eventItem.Person)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<FamilyEventDto>>(events);
    }
}
