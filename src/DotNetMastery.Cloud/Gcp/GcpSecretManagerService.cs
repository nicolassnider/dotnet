using System.Collections.Concurrent;
using System.Text.Json;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Gcp;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates Google Cloud Secret Manager client patterns (Google.Cloud.SecretManager.V1).
/// <para>
/// <b>NOTE:</b> This is an in-memory test double using a concurrent dictionary.
/// In production, use the official <c>Google.Cloud.SecretManager.V1</c> package (<c>SecretManagerServiceClient</c>).
/// </para>
/// </summary>
public class GcpSecretManagerService : ISecretManagerService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Gcp;

    private readonly string _projectId;
    private readonly ConcurrentDictionary<string, string> _secrets = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new simulated GCP Secret Manager client for the specified project.
    /// </summary>
    /// <param name="projectId">Google Cloud project identifier.</param>
    public GcpSecretManagerService(string projectId = "my-gcp-project")
    {
        _projectId = projectId;
    }

    /// <inheritdoc />
    public Task<string?> GetSecretAsync(string secretName, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretName);
        _secrets.TryGetValue(secretName, out string? value);
        return Task.FromResult(value);
    }

    /// <inheritdoc />
    public Task SetSecretAsync(string secretName, string secretValue, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretName);
        _secrets[secretName] = secretValue;
        return Task.CompletedTask;
    }
}

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates Google Cloud Pub/Sub messaging client patterns (Google.Cloud.PubSub.V1).
/// <para>
/// <b>NOTE:</b> This is an in-memory test double using concurrent queues.
/// In production, use the official <c>Google.Cloud.PubSub.V1</c> package (<c>PublisherClient</c>, <c>SubscriberClient</c>).
/// </para>
/// </summary>
public class GcpPubSubQueueService : IMessageQueueService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Gcp;

    private readonly ConcurrentDictionary<string, ConcurrentQueue<CloudMessage<string>>> _topics = new();

    /// <inheritdoc />
    public Task PublishMessageAsync<T>(string queueOrTopic, T message, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueOrTopic);

        var queue = _topics.GetOrAdd(queueOrTopic, _ => new ConcurrentQueue<CloudMessage<string>>());
        string serialized = JsonSerializer.Serialize(message);
        var cloudMessage = new CloudMessage<string>(
            MessageId: Guid.NewGuid().ToString("N"),
            Payload: serialized,
            EnqueuedAtUtc: DateTime.UtcNow,
            ReceiptHandle: $"ack-id-{Guid.NewGuid():N}");

        queue.Enqueue(cloudMessage);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CloudMessage<T>>> ReceiveMessagesAsync<T>(
        string queueOrSubscription,
        int maxMessages = 10,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueOrSubscription);

        var results = new List<CloudMessage<T>>();
        if (_topics.TryGetValue(queueOrSubscription, out var queue))
        {
            while (results.Count < maxMessages && queue.TryDequeue(out var rawMsg))
            {
                var payload = JsonSerializer.Deserialize<T>(rawMsg.Payload);
                if (payload != null)
                {
                    results.Add(new CloudMessage<T>(
                        rawMsg.MessageId,
                        payload,
                        rawMsg.EnqueuedAtUtc,
                        rawMsg.ReceiptHandle));
                }
            }
        }

        return Task.FromResult<IReadOnlyList<CloudMessage<T>>>(results);
    }
}

/// <summary>
/// [Educational Simulated Token Service]
/// Simulates Google Cloud Workload Identity Federation (ADC).
/// <para>
/// <b>NOTE:</b> Returns a simulated mock token for offline demonstration.
/// In production, use Google Application Default Credentials with Workload Identity.
/// </para>
/// </summary>
public class GcpWorkloadIdentityService : ICloudIdentityService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Gcp;

    /// <inheritdoc />
    public Task<CloudIdentityToken> AcquireTokenAsync(string scopeOrAudience, CancellationToken ct = default)
    {
        var token = new CloudIdentityToken(
            Token: $"gcp-oauth2-token-{Guid.NewGuid():N}",
            ExpiresAtUtc: DateTime.UtcNow.AddHours(1),
            IdentityProvider: "Google Cloud Workload Identity",
            PrincipalId: "sa-dotnet-app@my-gcp-project.iam.gserviceaccount.com");

        return Task.FromResult(token);
    }
}
