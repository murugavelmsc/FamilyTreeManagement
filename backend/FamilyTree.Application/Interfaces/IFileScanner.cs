namespace FamilyTree.Application.Interfaces;

public sealed record FileScanResult(bool IsClean, string? ThreatName = null);

public interface IFileScanner
{
    Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default);
}
