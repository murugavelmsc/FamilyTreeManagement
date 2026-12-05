namespace FamilyTree.Application.DTOs;

public class FamilyDto
{
    public Guid Id { get; set; }
    public string FamilyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FamilyCode { get; set; } = string.Empty;
    public string? Origin { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public bool IsPrivate { get; set; }
    public Guid? OwnerId { get; set; }
    public string TimeZoneId { get; set; } = "UTC";
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
}

public class CreateFamilyDto
{
    public string FamilyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? FamilyCode { get; set; }
    public string? Origin { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public bool IsPrivate { get; set; } = true;
    public string TimeZoneId { get; set; } = "UTC";
}

public class UpdateFamilyDto
{
    public Guid Id { get; set; }
    public string FamilyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? FamilyCode { get; set; }
    public string? Origin { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public bool IsPrivate { get; set; } = true;
    public string? TimeZoneId { get; set; }
}

public class TransferFamilyOwnershipDto
{
    public Guid NewOwnerId { get; set; }
}
