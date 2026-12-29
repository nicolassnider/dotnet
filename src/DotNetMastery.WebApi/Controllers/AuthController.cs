using System.Security.Claims;
using DotNetMastery.Core.Security;
using DotNetMastery.WebApi.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotNetMastery.WebApi.Controllers;

/// <summary>
/// Demonstrates OAuth 2.0 / JWT login, role-based authorization, OWASP BOLA/IDOR resource ownership checks,
/// and SSRF outbound URL validation.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly JwtTokenService _jwtService;

    // Simulated user credentials database with securely hashed passwords
    private static readonly Dictionary<string, (string UserId, string PasswordHash, string[] Roles)> UsersDb = new(StringComparer.OrdinalIgnoreCase)
    {
        ["alice@example.com"] = ("user_101", PasswordHasher.HashPassword("SecurePassword123!"), ["User"]),
        ["admin@example.com"] = ("user_999", PasswordHasher.HashPassword("AdminSecretPassword2026!"), ["Admin", "User"])
    };

    // Simulated documents for IDOR verification
    private static readonly List<OwaspMitigations.DocumentRecord> DocumentsDb =
    [
        new(1, "user_101", "Confidential Medical Report for Alice"),
        new(2, "user_102", "Tax Information for Bob"),
        new(3, "user_999", "Company Financial Audit")
    ];

    /// <summary>
    /// Initializes a new instance of <see cref="AuthController"/>.
    /// </summary>
    /// <param name="jwtService">JWT token issuer and validator.</param>
    public AuthController(JwtTokenService jwtService)
    {
        _jwtService = jwtService;
    }

    /// <summary>Request payload for credential-based login.</summary>
    /// <param name="Email">Registered account email address.</param>
    /// <param name="Password">Plaintext password verified against the stored PBKDF2 hash.</param>
    public record LoginRequest(string Email, string Password);

    /// <summary>Response payload containing an issued OAuth 2.0 Bearer access token.</summary>
    /// <param name="AccessToken">Signed JWT access token.</param>
    /// <param name="TokenType">Token scheme (<c>Bearer</c>).</param>
    /// <param name="ExpiresInSeconds">Token lifetime in seconds.</param>
    public record LoginResponse(string AccessToken, string TokenType, int ExpiresInSeconds);

    /// <summary>
    /// Authenticates a user and issues a signed JWT Bearer token.
    /// </summary>
    /// <param name="request">User credentials.</param>
    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Email and password are required." });
        }

        if (!UsersDb.TryGetValue(request.Email, out var userData))
        {
            // Generic message to avoid username enumeration
            return Unauthorized(new { error = "Invalid credentials." });
        }

        bool isPasswordValid = PasswordHasher.VerifyPassword(request.Password, userData.PasswordHash);
        if (!isPasswordValid)
        {
            return Unauthorized(new { error = "Invalid credentials." });
        }

        string token = _jwtService.GenerateToken(userData.UserId, request.Email, userData.Roles, TimeSpan.FromHours(1));
        return Ok(new LoginResponse(token, "Bearer", 3600));
    }

    /// <summary>
    /// Returns identity claims for the currently authenticated caller.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public IActionResult GetCurrentUserProfile()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        string? email = User.FindFirstValue(ClaimTypes.Email);
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        return Ok(new
        {
            UserId = userId,
            Email = email,
            Roles = roles,
            Message = "Access granted to authenticated profile."
        });
    }

    /// <summary>
    /// Administrative endpoint restricted to callers holding the <c>Admin</c> role.
    /// </summary>
    [HttpGet("admin-only")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetAdminDashboard()
    {
        return Ok(new
        {
            Status = "Admin privileges confirmed.",
            AccessTimestampUtc = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Retrieves a document after enforcing OWASP A01 (BOLA/IDOR) ownership or admin authorization.
    /// </summary>
    /// <param name="id">Target document identifier.</param>
    [HttpGet("document/{id:int}")]
    [Authorize]
    public IActionResult GetDocumentWithIdorProtection(int id)
    {
        string? currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized();
        }

        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var document = DocumentsDb.FirstOrDefault(d => d.Id == id);

        if (document == null)
        {
            return NotFound(new { error = $"Document {id} not found." });
        }

        // OWASP A01 BOLA/IDOR Defense: verify ownership or admin role
        if (!OwaspMitigations.CanAccessDocument(document, currentUserId, roles))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                error = "Access denied: you do not have permission to view this document (IDOR protected)."
            });
        }

        return Ok(document);
    }

    /// <summary>Request payload containing an outbound URL to validate against SSRF rules.</summary>
    /// <param name="Url">Destination URL to inspect.</param>
    public record ValidateUrlRequest(string Url);

    /// <summary>
    /// Validates whether a target URL is safe for server-side outbound HTTP requests (OWASP A10 SSRF defense).
    /// </summary>
    /// <param name="request">URL validation request.</param>
    [HttpPost("validate-url")]
    [Authorize]
    public IActionResult ValidateSsrfUrl([FromBody] ValidateUrlRequest request)
    {
        bool isSafe = OwaspMitigations.IsSafeOutboundUrl(request.Url);
        return Ok(new
        {
            Url = request.Url,
            IsSafeForOutbound = isSafe,
            Reason = isSafe ? "URL passed SSRF security checks." : "URL was blocked: internal IP, cloud metadata, or non-HTTPS scheme."
        });
    }
}
