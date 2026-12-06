using FamilyTree.Domain.Enums;

namespace FamilyTree.Application.DTOs;

public class MediaDto
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public MediaType MediaType { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }
    public string? AlbumName { get; set; }
    public DateTime? CapturedDate { get; set; }
    public string? LocationName { get; set; }
    public string? Tags { get; set; }
    public string? UploadedBy { get; set; }
    public DateTime UploadedDate { get; set; }
    public int ViewCount { get; set; }
}
