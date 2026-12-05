namespace FamilyTree.Application.Interfaces;

public interface IBlobStorageService
{
    Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default);

    Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default) => Task.CompletedTask;

    async Task<Stream?> DownloadAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        throw new NotSupportedException("Blob download is not supported by this storage implementation.");
    }
}
