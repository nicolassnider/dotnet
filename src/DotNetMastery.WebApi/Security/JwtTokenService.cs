using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace DotNetMastery.WebApi.Security;

/// <summary>
/// Handles OAuth 2.0 / OpenID Connect JSON Web Token (JWT) generation and validation.
/// Implements standard claims (sub, email, role, jti, exp) and strict signature verification.
/// <para>
/// <b>SECURITY NOTE:</b> The default signing key provided is strictly for local testing, demo,
/// and educational exercises. In production, never hardcode cryptographic keys; inject them via
/// configuration backed by a secure secret store such as Azure Key Vault, AWS Secrets Manager,
/// or Google Cloud Secret Manager. Keys for HMAC-SHA256 must be at least 256 bits (32 bytes).
/// </para>
/// </summary>
public class JwtTokenService
{
    /// <summary>Default JWT issuer claim (<c>iss</c>) used for local demos and tests.</summary>
    public const string DefaultIssuer = "DotNetMastery.IdP";

    /// <summary>Default JWT audience claim (<c>aud</c>) used for local demos and tests.</summary>
    public const string DefaultAudience = "DotNetMastery.Api";

    /// <summary>
    /// Insecure fixed signing key used exclusively for local demonstration and automated testing.
    /// </summary>
    public const string InsecureDevelopmentSigningKey = "DotNetMasterySuperSecretKeyForJwtAuthentication2026!";

    private readonly SymmetricSecurityKey _signingKey;
    private readonly string _issuer;
    private readonly string _audience;

    /// <summary>
    /// Initializes a new <see cref="JwtTokenService"/> enforcing a minimum 256-bit (32-byte) HMAC-SHA256 signing key.
    /// </summary>
    /// <param name="secretKey">UTF-8 secret key of at least 32 bytes.</param>
    /// <param name="issuer">Expected JWT issuer (<c>iss</c>).</param>
    /// <param name="audience">Expected JWT audience (<c>aud</c>).</param>
    public JwtTokenService(
        string secretKey = InsecureDevelopmentSigningKey,
        string issuer = DefaultIssuer,
        string audience = DefaultAudience)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretKey);

        byte[] keyBytes = Encoding.UTF8.GetBytes(secretKey);
        if (keyBytes.Length < 32)
        {
            throw new ArgumentException(
                $"JWT signing key must be at least 256 bits (32 bytes) for HMAC-SHA256 security. Provided: {keyBytes.Length} bytes.",
                nameof(secretKey));
        }

        _issuer = issuer;
        _audience = audience;
        _signingKey = new SymmetricSecurityKey(keyBytes);
    }

    /// <summary>Gets the symmetric HMAC-SHA256 signing key used to sign and validate tokens.</summary>
    public SymmetricSecurityKey SigningKey => _signingKey;

    /// <summary>Gets the configured JWT issuer (<c>iss</c>).</summary>
    public string Issuer => _issuer;

    /// <summary>Gets the configured JWT audience (<c>aud</c>).</summary>
    public string Audience => _audience;

    /// <summary>
    /// Issues a signed JWT containing standard subject, email, token ID (<c>jti</c>), and role claims.
    /// </summary>
    /// <param name="userId">Unique user identifier (<c>sub</c> / <see cref="ClaimTypes.NameIdentifier"/>).</param>
    /// <param name="email">User email address.</param>
    /// <param name="roles">Assigned authorization roles.</param>
    /// <param name="lifetime">Optional token lifetime (defaults to 1 hour).</param>
    public string GenerateToken(
        string userId,
        string email,
        IEnumerable<string> roles,
        TimeSpan? lifetime = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, userId)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;
        var expires = now.Add(lifetime ?? TimeSpan.FromHours(1));
        var notBefore = expires < now ? expires.AddMinutes(-1) : now;

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            NotBefore = notBefore,
            Expires = expires,
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = credentials
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(tokenDescriptor);
        return handler.WriteToken(token);
    }

    /// <summary>
    /// Validates a JWT's signature, issuer, audience, and lifetime with zero clock skew.
    /// </summary>
    /// <param name="token">Compact JWT string.</param>
    /// <returns>The validated <see cref="ClaimsPrincipal"/>, or <see langword="null"/> if validation fails.</returns>
    public ClaimsPrincipal? ValidateToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _signingKey,
            ValidateIssuer = true,
            ValidIssuer = _issuer,
            ValidateAudience = true,
            ValidAudience = _audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero // Strict lifetime without 5-minute leeway
        };

        try
        {
            return handler.ValidateToken(token, validationParameters, out _);
        }
        catch
        {
            return null;
        }
    }
}
