namespace DotNetMastery.Cloud.Abstractions;

/// <summary>
/// Envelope representing a deserialized message consumed from a cloud queue or topic subscription.
/// </summary>
/// <typeparam name="T">Payload DTO type.</typeparam>
/// <param name="MessageId">Broker-assigned unique message identifier.</param>
/// <param name="Payload">Deserialized message payload.</param>
/// <param name="EnqueuedAtUtc">UTC timestamp when the message was enqueued.</param>
/// <param name="ReceiptHandle">Broker acknowledgment handle used to complete or delete the message.</param>
public record CloudMessage<T>(
    string MessageId,
    T Payload,
    DateTime EnqueuedAtUtc,
    string ReceiptHandle);

/// <summary>
/// Cloud-agnostic abstraction for Message Queuing and Asynchronous Event-driven pipelines.
/// Maps to Azure Service Bus / Storage Queues, AWS SQS / SNS, and GCP Cloud Pub/Sub.
/// </summary>
public interface IMessageQueueService
{
    /// <summary>Gets the cloud provider backing this messaging service.</summary>
    CloudProvider Provider { get; }

    /// <summary>
    /// Serializes and publishes a message to the specified queue or topic.
    /// </summary>
    /// <typeparam name="T">Message payload type.</typeparam>
    /// <param name="queueOrTopic">Target queue or topic name.</param>
    /// <param name="message">Payload instance to publish.</param>
    /// <param name="ct">Cancellation token.</param>
    Task PublishMessageAsync<T>(string queueOrTopic, T message, CancellationToken ct = default);

    /// <summary>
    /// Receives and deserializes up to <paramref name="maxMessages"/> messages from a queue or subscription.
    /// </summary>
    /// <typeparam name="T">Expected message payload type.</typeparam>
    /// <param name="queueOrSubscription">Source queue or subscription name.</param>
    /// <param name="maxMessages">Maximum number of messages to retrieve in a single batch.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<CloudMessage<T>>> ReceiveMessagesAsync<T>(
        string queueOrSubscription,
        int maxMessages = 10,
        CancellationToken ct = default);
}
