namespace FamilyTree.Application.DTOs;

public class DocumentDto
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string Category { get; set; } = "Other";
    public string FilePath { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }
    public Guid DocumentGroupId { get; set; }
    public int VersionNumber { get; set; }
    public bool IsCurrent { get; set; }
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; }
    public DateTime UploadedDate { get; set; }
}

public class CreateDocumentDto
{
    public Guid PersonId { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "Other";
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; } = FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly;
}

public class UpdateDocumentDto
{
    public Guid Id { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "Other";
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; } = FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly;
}

public class UploadDocumentDto
{
    public Guid PersonId { get; set; }
    public string? DocumentName { get; set; }
    public string? DocumentType { get; set; }
    public string Category { get; set; } = "Other";
    public string? Description { get; set; }
    public Guid? VersionOfDocumentId { get; set; }
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; } = FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly;
}
