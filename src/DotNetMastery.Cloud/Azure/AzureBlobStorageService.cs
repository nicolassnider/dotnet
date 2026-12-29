using System.Collections.Concurrent;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Azure;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates Azure Blob Storage client patterns (corresponding to Azure.Storage.Blobs SDK).
/// <para>
/// <b>NOTE:</b> This is an in-memory test double designed for offline architectural demonstration and testing.
/// It uses a <see cref="ConcurrentDictionary{TKey,TValue}"/> to simulate storage operations and returns canonical
/// Azure Blob Storage URIs without requiring live Azure subscriptions, connection strings, or network connectivity.
/// In production, replace this fake with an adapter wrapping <c>Azure.Storage.Blobs.BlobServiceClient</c>.
/// </para>
/// In Azure, storage is organized as: Storage Account -&gt; Blob Container -&gt; Block/Append/Page Blob.
/// Recommended auth: DefaultAzureCredential (Entra ID) rather than account connection strings.
/// </summary>
public class AzureBlobStorageService : IBlobStorageService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Azure;

    private readonly string _storageAccountName;
    private readonly ConcurrentDictionary<string, byte[]> _blobStore = new();

    /// <summary>
    /// Initializes a new simulated Azure Blob Storage service for the specified storage account.
    /// </summary>
    /// <param name="storageAccountName">Azure storage account name used in canonical blob URIs.</param>
    public AzureBlobStorageService(string storageAccountName = "mystorageacct")
    {
        _storageAccountName = storageAccountName;
    }

    /// <inheritdoc />
    public async Task<string> UploadBlobAsync(
        string containerOrBucket,
        string blobName,
        Stream content,
        string contentType = "application/octet-stream",
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerOrBucket);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        using var memoryStream = new MemoryStream();
        await content.CopyToAsync(memoryStream, ct);
        byte[] data = memoryStream.ToArray();

        string key = BuildKey(containerOrBucket, blobName);
        _blobStore[key] = data;

        // Return Azure Blob Storage standard canonical URI
        return $"https://{_storageAccountName}.blob.core.windows.net/{containerOrBucket}/{blobName}";
    }

    /// <inheritdoc />
    public Task<Stream?> DownloadBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        if (_blobStore.TryGetValue(key, out byte[]? data))
        {
            Stream stream = new MemoryStream(data);
            return Task.FromResult<Stream?>(stream);
        }

        return Task.FromResult<Stream?>(null);
    }

    /// <inheritdoc />
    public Task<bool> BlobExistsAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        return Task.FromResult(_blobStore.ContainsKey(key));
    }

    /// <inheritdoc />
    public Task<bool> DeleteBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        return Task.FromResult(_blobStore.TryRemove(key, out _));
    }

    private static string BuildKey(string container, string blobName) => $"{container.ToLowerInvariant()}/{blobName}";
}
