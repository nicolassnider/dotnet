using System.Collections.Concurrent;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Gcp;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates Google Cloud Storage (GCS) client patterns (Google.Cloud.Storage.V1).
/// <para>
/// <b>NOTE:</b> This is an in-memory simulation (test double) using a concurrent dictionary for offline demonstrations.
/// In production, use the official <c>Google.Cloud.Storage.V1</c> package (<c>StorageClient</c>)
/// with Google Application Default Credentials (ADC) or GKE Workload Identity.
/// </para>
/// </summary>
public class GcpCloudStorageService : IBlobStorageService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Gcp;

    private readonly ConcurrentDictionary<string, byte[]> _gcsStore = new();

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
        _gcsStore[key] = data;

        // Google Cloud Storage canonical URL format
        return $"https://storage.googleapis.com/{containerOrBucket}/{blobName}";
    }

    /// <inheritdoc />
    public Task<Stream?> DownloadBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        if (_gcsStore.TryGetValue(key, out byte[]? data))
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
        return Task.FromResult(_gcsStore.ContainsKey(key));
    }

    /// <inheritdoc />
    public Task<bool> DeleteBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        return Task.FromResult(_gcsStore.TryRemove(key, out _));
    }

    private static string BuildKey(string bucket, string objectName) => $"{bucket}/{objectName}";
}
