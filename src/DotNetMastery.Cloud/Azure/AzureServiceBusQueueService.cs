using System.Collections.Concurrent;
using System.Text.Json;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Azure;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates Azure Service Bus queue &amp; topic messaging patterns.
/// <para>
/// <b>NOTE:</b> This is an in-memory test double using concurrent queues for offline testing.
/// In production, use the official <c>Azure.Messaging.ServiceBus</c> SDK (<c>ServiceBusClient</c>, <c>ServiceBusSender</c>, <c>ServiceBusProcessor</c>).
/// </para>
/// </summary>
public class AzureServiceBusQueueService : IMessageQueueService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Azure;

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
            ReceiptHandle: Guid.NewGuid().ToString("D"));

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
/// Simulates Azure passwordless identity using Azure AD / Entra ID Managed Identity
/// and the DefaultAzureCredential token resolution chain.
/// <para>
/// <b>NOTE:</b> Returns a simulated mock token for offline architectural demonstration.
/// In production, use <c>Azure.Identity.DefaultAzureCredential</c> with real Azure Managed Identity.
/// </para>
/// </summary>
public class AzureManagedIdentityService : ICloudIdentityService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Azure;

    /// <inheritdoc />
    public Task<CloudIdentityToken> AcquireTokenAsync(string scopeOrAudience, CancellationToken ct = default)
    {
        // DefaultAzureCredential simulates acquiring a JWT bearer token for the target Azure resource
        var token = new CloudIdentityToken(
            Token: $"eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9.azure.{Guid.NewGuid():N}",
            ExpiresAtUtc: DateTime.UtcNow.AddHours(1),
            IdentityProvider: "Microsoft Entra ID (Managed Identity)",
            PrincipalId: "spn:azure-app-identity-guid");

        return Task.FromResult(token);
    }
}
