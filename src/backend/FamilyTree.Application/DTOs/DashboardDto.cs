namespace FamilyTree.Application.DTOs;

public class DashboardMetricDto
{
    public DateTime? Date { get; set; }
    public int Count { get; set; }
}

public class DashboardMetricsDto
{
    public DashboardMetricDto Birthday { get; set; } = new();
    public DashboardMetricDto Wedding { get; set; } = new();
    public DashboardMetricDto Outing { get; set; } = new();
    public DashboardMetricDto Functions { get; set; } = new();
    public int TotalFamilyMembers { get; set; }
    public int LivingMembers { get; set; }
    public int DeceasedMembers { get; set; }
    public int Generations { get; set; }
    public int Countries { get; set; }
    public int Cities { get; set; }
    public int Families { get; set; }
    public IEnumerable<DashboardBucketDto> MembersByGeneration { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardBucketDto> MembersByGender { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardBucketDto> MembersByCountry { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardBucketDto> MembersByCity { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardBucketDto> BirthsByYear { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardBucketDto> DeathsByYear { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardBucketDto> FamilyGrowth { get; set; } = Array.Empty<DashboardBucketDto>();
    public IEnumerable<DashboardLocationDto> MigrationMap { get; set; } = Array.Empty<DashboardLocationDto>();
}

public class DashboardBucketDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class DashboardLocationDto
{
    public string LocationName { get; set; } = string.Empty;
    public string? LocationType { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int Count { get; set; }
}
