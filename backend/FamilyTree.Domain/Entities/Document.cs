using FamilyTree.Domain.Enums;

namespace FamilyTree.Domain.Entities;

public class Document : BaseEntity
{
    public Guid PersonId { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string Category { get; set; } = "Other";
    public string FilePath { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }
    public Guid DocumentGroupId { get; set; }
    public int VersionNumber { get; set; } = 1;
    public bool IsCurrent { get; set; } = true;
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.FamilyOnly;
    public DateTime UploadedDate { get; set; }

    // Navigation property
    public Person? Person { get; set; }
}
