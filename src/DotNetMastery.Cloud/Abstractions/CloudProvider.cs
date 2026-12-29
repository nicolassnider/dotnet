namespace DotNetMastery.Cloud.Abstractions;

/// <summary>
/// Supported major cloud providers for enterprise .NET workloads.
/// </summary>
public enum CloudProvider
{
    /// <summary>Microsoft Azure cloud platform.</summary>
    Azure,

    /// <summary>Amazon Web Services (AWS) cloud platform.</summary>
    Aws,

    /// <summary>Google Cloud Platform (GCP).</summary>
    Gcp
}
