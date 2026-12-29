using System.Security.Cryptography;

namespace DotNetMastery.Core.Security;

/// <summary>
/// Implements educational password hashing adhering to OWASP recommendations:
/// <list type="bullet">
///   <item><description>Uses PBKDF2 (<see cref="Rfc2898DeriveBytes"/>) with HMACSHA512.</description></item>
///   <item><description>Default 100,000 iterations with bounded range (50,000 - 1,000,000) to mitigate CPU-exhaustion DoS attacks.</description></item>
///   <item><description>128-bit (16 bytes) cryptographically secure pseudorandom salt (CSPRNG).</description></item>
///   <item><description>Constant-time comparison (<see cref="CryptographicOperations.FixedTimeEquals(ReadOnlySpan{byte}, ReadOnlySpan{byte})"/>) to prevent timing side-channel attacks.</description></item>
///   <item><description>Robust validation against malformed Base64 payload data.</description></item>
/// </list>
/// <para>
/// <b>NOTE:</b> This is an educational reference implementation. In enterprise production systems,
/// prefer ASP.NET Core Identity's <c>IPasswordHasher&lt;TUser&gt;</c> or modern memory-hard password
/// hashing algorithms such as Argon2id (<c>Konscious.Security.Cryptography.Argon2</c>) to resist GPU/ASIC cracking.
/// </para>
/// </summary>
public static class PasswordHasher
{
    /// <summary>Default PBKDF2 iteration count balancing brute-force resistance and latency.</summary>
    public const int DefaultIterations = 100_000;

    /// <summary>Minimum permitted PBKDF2 iteration count to reject weak hashes.</summary>
    public const int MinIterations = 50_000;

    /// <summary>Maximum permitted PBKDF2 iteration count to prevent CPU-exhaustion DoS attacks.</summary>
    public const int MaxIterations = 1_000_000;

    private const int SaltSize = 16;       // 128 bits
    private const int KeySize = 32;        // 256 bits
    private static readonly HashAlgorithmName HashAlgorithm = HashAlgorithmName.SHA512;

    /// <summary>
    /// Hashes a plaintext password using PBKDF2 with HMAC-SHA512 and a random salt.
    /// </summary>
    public static string HashPassword(string password, int iterations = DefaultIterations)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        if (iterations < MinIterations || iterations > MaxIterations)
        {
            throw new ArgumentOutOfRangeException(
                nameof(iterations),
                $"Iterations must be between {MinIterations:N0} and {MaxIterations:N0} to prevent weak hashing or CPU DoS.");
        }

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithm,
            KeySize);

        // Format: {iterations}.{salt-base64}.{hash-base64}
        return $"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    /// <summary>
    /// Verifies a plaintext password against a stored PBKDF2 hash string.
    /// Validates iteration bounds and returns false safely if data is malformed.
    /// </summary>
    public static bool VerifyPassword(string password, string hashedPassword)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hashedPassword))
        {
            return false;
        }

        string[] parts = hashedPassword.Split('.', 3);
        if (parts.Length != 3)
        {
            return false;
        }

        // Validate iterations parameter with security bounds
        if (!int.TryParse(parts[0], out int iterations) || iterations < MinIterations || iterations > MaxIterations)
        {
            return false;
        }

        // Safely parse salt
        byte[] salt;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length < SaltSize)
        {
            return false;
        }

        // Safely parse expected hash
        byte[] expectedHash;
        try
        {
            expectedHash = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (expectedHash.Length < KeySize)
        {
            return false;
        }

        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithm,
            expectedHash.Length);

        // Fixed-time comparison protects against timing analysis attacks
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
