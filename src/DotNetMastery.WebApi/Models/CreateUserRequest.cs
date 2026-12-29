using System.ComponentModel.DataAnnotations;

namespace DotNetMastery.WebApi.Models;

/// <summary>
/// Data Transfer Object (DTO) for creating a user, demonstrating Model Binding and DataAnnotations validation.
/// </summary>
public class CreateUserRequest
{
    /// <summary>Gets or sets the user's full name (2 to 100 characters).</summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the user's validated email address.</summary>
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email address format.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets the user's age (must be between 18 and 120).</summary>
    [Range(18, 120, ErrorMessage = "Age must be between 18 and 120.")]
    public int Age { get; set; }
}

/// <summary>
/// Response DTO representing a persisted user returned by the Users API.
/// </summary>
/// <param name="Id">Unique user identifier.</param>
/// <param name="Name">User display name.</param>
/// <param name="Email">User email address.</param>
/// <param name="Age">User age in years.</param>
/// <param name="CreatedAtUtc">UTC timestamp when the user was created.</param>
public record UserResponse(int Id, string Name, string Email, int Age, DateTime CreatedAtUtc);
