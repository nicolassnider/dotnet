namespace DotNetMastery.Cloud.Abstractions;

/// <summary>
/// Cloud-agnostic abstraction for Secret Management across Azure Key Vault, AWS Secrets Manager, and GCP Secret Manager.
/// Centralizes retrieval of database connection strings, API tokens, and cryptographic keys.
/// </summary>
public interface ISecretManagerService
{
    /// <summary>Gets the cloud provider backing this secret manager.</summary>
    CloudProvider Provider { get; }

    /// <summary>
    /// Retrieves the latest value for <paramref name="secretName"/>, or <see langword="null"/> if not found.
    /// </summary>
    /// <param name="secretName">Logical name of the secret.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<string?> GetSecretAsync(string secretName, CancellationToken ct = default);

    /// <summary>
    /// Creates or updates a secret value in the configured vault.
    /// </summary>
    /// <param name="secretName">Logical name of the secret.</param>
    /// <param name="secretValue">Secret value to persist.</param>
    /// <param name="ct">Cancellation token.</param>
    Task SetSecretAsync(string secretName, string secretValue, CancellationToken ct = default);
}
