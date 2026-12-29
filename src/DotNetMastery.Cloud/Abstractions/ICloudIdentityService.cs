namespace DotNetMastery.Cloud.Abstractions;

/// <summary>
/// Represents a short-lived workload identity token issued by a cloud identity provider.
/// </summary>
/// <param name="Token">Bearer or session token string.</param>
/// <param name="ExpiresAtUtc">UTC expiration timestamp of the token.</param>
/// <param name="IdentityProvider">Name of the issuing identity provider (e.g., Entra ID, AWS STS, GCP Workload Identity).</param>
/// <param name="PrincipalId">Identifier of the authenticated workload principal or role.</param>
public record CloudIdentityToken(
    string Token,
    DateTime ExpiresAtUtc,
    string IdentityProvider,
    string PrincipalId);

/// <summary>
/// Cloud-agnostic abstraction for passwordless identity and workload federation:
/// - Azure: Entra ID Managed Identity / DefaultAzureCredential
/// - AWS: IAM Roles for Service Accounts (IRSA) / AWS STS
/// - GCP: Workload Identity / Google Application Default Credentials (ADC)
/// </summary>
public interface ICloudIdentityService
{
    /// <summary>Gets the cloud provider backing this identity service.</summary>
    CloudProvider Provider { get; }

    /// <summary>
    /// Acquires a short-lived token scoped to the target cloud resource or audience.
    /// </summary>
    /// <param name="scopeOrAudience">Target OAuth scope or resource audience.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<CloudIdentityToken> AcquireTokenAsync(string scopeOrAudience, CancellationToken ct = default);
}
