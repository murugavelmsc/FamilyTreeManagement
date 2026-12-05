using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using FamilyTree.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace FamilyTree.Infrastructure.Services;

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobContainerClient _containerClient;

    public BlobStorageService(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AzureBlobStorage")
                               ?? configuration["AzureBlobStorage:ConnectionString"];
        var containerName = configuration["AzureBlobStorage:ContainerName"] ?? "documents";

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Azure Blob Storage connection string is not configured.");
        }

        _containerClient = new BlobContainerClient(connectionString, containerName);
        _containerClient.CreateIfNotExists(PublicAccessType.None);
    }

    public async Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var blob = _containerClient.GetBlobClient($"{Guid.NewGuid():N}-{fileName}");
        await blob.UploadAsync(stream, new BlobHttpHeaders { ContentType = contentType }, cancellationToken: cancellationToken);
        return blob.Uri.ToString();
    }

    public async Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(fileUrl, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Host, _containerClient.Uri.Host, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The document URL does not belong to the configured blob account.");

        var path = uri.AbsolutePath.Trim('/');
        var prefix = _containerClient.Name + "/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The document URL does not belong to the configured container.");

        var blobName = Uri.UnescapeDataString(path[prefix.Length..]);
        if (string.IsNullOrWhiteSpace(blobName))
            throw new InvalidOperationException("The document URL does not identify a blob.");

        await _containerClient.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    public async Task<Stream?> DownloadAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(fileUrl, UriKind.Absolute, out var uri))
            return null;

        var path = uri.AbsolutePath.Trim('/');
        var containerPrefix = _containerClient.Name + "/";
        var blobName = path.StartsWith(containerPrefix, StringComparison.OrdinalIgnoreCase)
            ? path[containerPrefix.Length..]
            : path;
        blobName = Uri.UnescapeDataString(blobName);
        if (string.IsNullOrWhiteSpace(blobName))
            return null;

        try
        {
            var response = await _containerClient.GetBlobClient(blobName).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return response.Value.Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }
}
