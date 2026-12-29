using System.Collections.Concurrent;
using System.Text.Json;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Aws;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates AWS Secrets Manager client patterns (AWSSDK.SecretsManager).
/// <para>
/// <b>NOTE:</b> This is an in-memory simulation (test double). In production, use the official
/// <c>AWSSDK.SecretsManager</c> package (<c>IAmazonSecretsManager</c>) with KMS encryption.
/// </para>
/// </summary>
public class AwsSecretsManagerService : ISecretManagerService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Aws;

    private readonly string _region;
    private readonly ConcurrentDictionary<string, string> _secrets = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new simulated AWS Secrets Manager client for the specified region.
    /// </summary>
    /// <param name="region">AWS region identifier.</param>
    public AwsSecretsManagerService(string region = "us-east-1")
    {
        _region = region;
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
/// Simulates AWS Simple Queue Service (SQS) client patterns (AWSSDK.SQS).
/// <para>
/// <b>NOTE:</b> This is an in-memory test double using concurrent queues.
/// In production, use the official <c>AWSSDK.SQS</c> package (<c>IAmazonSQS</c>).
/// </para>
/// </summary>
public class AwsSqsQueueService : IMessageQueueService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Aws;

    private readonly ConcurrentDictionary<string, ConcurrentQueue<CloudMessage<string>>> _queues = new();

    /// <inheritdoc />
    public Task PublishMessageAsync<T>(string queueOrTopic, T message, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueOrTopic);

        var queue = _queues.GetOrAdd(queueOrTopic, _ => new ConcurrentQueue<CloudMessage<string>>());
        string serialized = JsonSerializer.Serialize(message);
        var cloudMessage = new CloudMessage<string>(
            MessageId: Guid.NewGuid().ToString("N"),
            Payload: serialized,
            EnqueuedAtUtc: DateTime.UtcNow,
            ReceiptHandle: Convert.ToBase64String(Guid.NewGuid().ToByteArray()));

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
        if (_queues.TryGetValue(queueOrSubscription, out var queue))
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
/// Simulates AWS IAM and STS token acquisition (e.g., IRSA in EKS or EC2 Instance Metadata Service).
/// <para>
/// <b>NOTE:</b> Returns a simulated mock token for offline demonstration.
/// In production, use <c>AWSSDK.SecurityToken</c> with IAM Roles / WebIdentity.
/// </para>
/// </summary>
public class AwsIamIdentityService : ICloudIdentityService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Aws;

    /// <inheritdoc />
    public Task<CloudIdentityToken> AcquireTokenAsync(string scopeOrAudience, CancellationToken ct = default)
    {
        var token = new CloudIdentityToken(
            Token: $"aws-session-token-{Guid.NewGuid():N}",
            ExpiresAtUtc: DateTime.UtcNow.AddHours(1),
            IdentityProvider: "AWS STS (AssumeRoleWithWebIdentity)",
            PrincipalId: "arn:aws:iam::123456789012:role/DotNetMasteryAppRole");

        return Task.FromResult(token);
    }
}
