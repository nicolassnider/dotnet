using System.Collections.Concurrent;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Aws;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates AWS Simple Storage Service (S3) client patterns.
/// <para>
/// <b>NOTE:</b> This is an in-memory test double using a concurrent dictionary to simulate S3 buckets and keys.
/// It returns standard S3 virtual-hosted URIs for demonstration.
/// In production, use the official <c>AWSSDK.S3</c> package (<c>IAmazonS3</c>) with IAM roles or IRSA in Kubernetes.
/// </para>
/// </summary>
public class AwsS3StorageService : IBlobStorageService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Aws;

    private readonly string _region;
    private readonly ConcurrentDictionary<string, byte[]> _s3Store = new();

    /// <summary>
    /// Initializes a new simulated AWS S3 storage service for the specified region.
    /// </summary>
    /// <param name="region">AWS region code used when formatting virtual-hosted S3 URIs.</param>
    public AwsS3StorageService(string region = "us-east-1")
    {
        _region = region;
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
        _s3Store[key] = data;

        // AWS S3 standard virtual-hosted-style URL
        return $"https://{containerOrBucket}.s3.{_region}.amazonaws.com/{blobName}";
    }

    /// <inheritdoc />
    public Task<Stream?> DownloadBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        if (_s3Store.TryGetValue(key, out byte[]? data))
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
        return Task.FromResult(_s3Store.ContainsKey(key));
    }

    /// <inheritdoc />
    public Task<bool> DeleteBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default)
    {
        string key = BuildKey(containerOrBucket, blobName);
        return Task.FromResult(_s3Store.TryRemove(key, out _));
    }

    private static string BuildKey(string bucket, string key) => $"{bucket}/{key}";
}
