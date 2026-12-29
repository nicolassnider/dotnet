using DotNetMastery.Cloud.Abstractions;
using DotNetMastery.Cloud.Aws;
using DotNetMastery.Cloud.Azure;
using DotNetMastery.Cloud.Gcp;

namespace DotNetMastery.Cloud.Factory;

/// <summary>
/// Factory contract for resolving cloud-agnostic storage, secret, queue, and identity services by <see cref="CloudProvider"/>.
/// </summary>
public interface ICloudServiceFactory
{
    /// <summary>Resolves the object/blob storage service for <paramref name="provider"/>.</summary>
    IBlobStorageService GetBlobStorage(CloudProvider provider);

    /// <summary>Resolves the secret manager service for <paramref name="provider"/>.</summary>
    ISecretManagerService GetSecretManager(CloudProvider provider);

    /// <summary>Resolves the asynchronous message queue service for <paramref name="provider"/>.</summary>
    IMessageQueueService GetMessageQueue(CloudProvider provider);

    /// <summary>Resolves the workload identity service for <paramref name="provider"/>.</summary>
    ICloudIdentityService GetIdentityService(CloudProvider provider);
}

/// <summary>
/// Central factory allowing multi-cloud or hybrid-cloud services to be resolved dynamically
/// based on runtime configuration or per-tenant policies.
/// <para>
/// <b>NOTE:</b> Demonstrates the Cloud Provider / Factory pattern using in-memory test doubles (fakes)
/// for Azure, AWS, and GCP. In production deployments, concrete implementations would wrap the official
/// cloud provider SDKs and use dependency injection (<c>IServiceCollection</c>) with options binding.
/// </para>
/// </summary>
public class CloudServiceFactory : ICloudServiceFactory
{
    private readonly Dictionary<CloudProvider, IBlobStorageService> _blobServices = new();
    private readonly Dictionary<CloudProvider, ISecretManagerService> _secretServices = new();
    private readonly Dictionary<CloudProvider, IMessageQueueService> _queueServices = new();
    private readonly Dictionary<CloudProvider, ICloudIdentityService> _identityServices = new();

    /// <summary>
    /// Initializes a new <see cref="CloudServiceFactory"/> with simulated implementations for Azure, AWS, and GCP.
    /// </summary>
    public CloudServiceFactory()
    {
        // Register Azure implementations
        _blobServices[CloudProvider.Azure] = new AzureBlobStorageService();
        _secretServices[CloudProvider.Azure] = new AzureKeyVaultSecretService();
        _queueServices[CloudProvider.Azure] = new AzureServiceBusQueueService();
        _identityServices[CloudProvider.Azure] = new AzureManagedIdentityService();

        // Register AWS implementations
        _blobServices[CloudProvider.Aws] = new AwsS3StorageService();
        _secretServices[CloudProvider.Aws] = new AwsSecretsManagerService();
        _queueServices[CloudProvider.Aws] = new AwsSqsQueueService();
        _identityServices[CloudProvider.Aws] = new AwsIamIdentityService();

        // Register GCP implementations
        _blobServices[CloudProvider.Gcp] = new GcpCloudStorageService();
        _secretServices[CloudProvider.Gcp] = new GcpSecretManagerService();
        _queueServices[CloudProvider.Gcp] = new GcpPubSubQueueService();
        _identityServices[CloudProvider.Gcp] = new GcpWorkloadIdentityService();
    }

    /// <inheritdoc />
    public IBlobStorageService GetBlobStorage(CloudProvider provider) => _blobServices[provider];

    /// <inheritdoc />
    public ISecretManagerService GetSecretManager(CloudProvider provider) => _secretServices[provider];

    /// <inheritdoc />
    public IMessageQueueService GetMessageQueue(CloudProvider provider) => _queueServices[provider];

    /// <inheritdoc />
    public ICloudIdentityService GetIdentityService(CloudProvider provider) => _identityServices[provider];
}
