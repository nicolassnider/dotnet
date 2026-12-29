namespace DotNetMastery.Cloud.Abstractions;

/// <summary>
/// Cloud-agnostic abstraction for Object/Blob storage across Azure Blob Storage, AWS S3, and GCP Cloud Storage.
/// Enables multi-cloud portability and simplifies local unit testing without direct cloud vendor SDK coupling.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>Gets the cloud provider backing this storage implementation.</summary>
    CloudProvider Provider { get; }

    /// <summary>
    /// Uploads a binary stream to the specified container or bucket and returns its canonical URI.
    /// </summary>
    /// <param name="containerOrBucket">Target container (Azure) or bucket name (AWS/GCP).</param>
    /// <param name="blobName">Object key or blob name.</param>
    /// <param name="content">Readable stream containing the blob payload.</param>
    /// <param name="contentType">MIME content type of the uploaded object.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<string> UploadBlobAsync(
        string containerOrBucket,
        string blobName,
        Stream content,
        string contentType = "application/octet-stream",
        CancellationToken ct = default);

    /// <summary>
    /// Downloads an object as a readable <see cref="Stream"/>, or returns <see langword="null"/> if it does not exist.
    /// </summary>
    /// <param name="containerOrBucket">Source container or bucket name.</param>
    /// <param name="blobName">Object key or blob name.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<Stream?> DownloadBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default);

    /// <summary>
    /// Checks whether the specified blob exists in the container or bucket.
    /// </summary>
    /// <param name="containerOrBucket">Container or bucket name.</param>
    /// <param name="blobName">Object key or blob name.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<bool> BlobExistsAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default);

    /// <summary>
    /// Deletes the specified blob if present and returns <see langword="true"/> when removed.
    /// </summary>
    /// <param name="containerOrBucket">Container or bucket name.</param>
    /// <param name="blobName">Object key or blob name.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<bool> DeleteBlobAsync(
        string containerOrBucket,
        string blobName,
        CancellationToken ct = default);
}
