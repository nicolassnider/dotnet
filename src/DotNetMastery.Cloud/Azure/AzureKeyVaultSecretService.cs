using System.Collections.Concurrent;
using DotNetMastery.Cloud.Abstractions;

namespace DotNetMastery.Cloud.Azure;

/// <summary>
/// [Educational In-Memory Fake / Mock]
/// Simulates Azure Key Vault secret management client patterns (Azure.Security.KeyVault.Secrets SDK).
/// <para>
/// <b>NOTE:</b> This is an in-memory simulation (test double) for offline demonstrations.
/// In production, use <c>Azure.Security.KeyVault.Secrets.SecretClient</c> or plug directly into <c>IConfiguration</c>
/// via <c>builder.Configuration.AddAzureKeyVault(new Uri(vaultUri), new DefaultAzureCredential());</c>.
/// </para>
/// </summary>
public class AzureKeyVaultSecretService : ISecretManagerService
{
    /// <inheritdoc />
    public CloudProvider Provider => CloudProvider.Azure;

    private readonly string _vaultUri;
    private readonly ConcurrentDictionary<string, string> _secrets = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new simulated Azure Key Vault client targeting <paramref name="vaultUri"/>.
    /// </summary>
    /// <param name="vaultUri">Canonical Key Vault URI.</param>
    public AzureKeyVaultSecretService(string vaultUri = "https://my-keyvault.vault.azure.net/")
    {
        _vaultUri = vaultUri;
    }

    /// <inheritdoc />
    public Task<string?> GetSecretAsync(string secretName, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretName);

        // Normalize secret names (Key Vault uses hyphens instead of underscores or colons)
        string normalizedKey = secretName.Replace(":", "--").Replace("_", "-");
        _secrets.TryGetValue(normalizedKey, out string? value);
        return Task.FromResult(value);
    }

    /// <inheritdoc />
    public Task SetSecretAsync(string secretName, string secretValue, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretName);
        string normalizedKey = secretName.Replace(":", "--").Replace("_", "-");
        _secrets[normalizedKey] = secretValue;
        return Task.CompletedTask;
    }
}
