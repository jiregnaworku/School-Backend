using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SchoolBackend.Dtos;

public class LoginRequestDto
{
    [Required]
    public string StaffId { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Payload for creating an administrator-managed account.</summary>
public sealed record CreateUserRequest
{
    [Required, MaxLength(50)]
    public required string StaffId { get; init; }

    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    [Required, EmailAddress, MaxLength(150)]
    public required string Email { get; init; }

    [Required]
    [MinLength(6)]
    [MaxLength(100)]
    public required string Password { get; init; }

    [Required]
    [RegularExpression("^(admin|director|registrar|teacher|accountant)$", ErrorMessage = "Role must be admin, director, registrar, teacher, or accountant.")]
    public required string Role { get; init; }

    public string? Phone { get; init; }
}

/// <summary>Payload for updating an administrator-managed account.</summary>
public sealed record UpdateUserRequest
{
    [Required, MaxLength(50)]
    public required string StaffId { get; init; }

    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    [Required, EmailAddress, MaxLength(150)]
    public required string Email { get; init; }

    [Required]
    [RegularExpression("^(admin|director|registrar|teacher|accountant)$", ErrorMessage = "Role must be admin, director, registrar, teacher, or accountant.")]
    public required string Role { get; init; }

    [MaxLength(50)]
    public string? Phone { get; init; }

    [MinLength(6), MaxLength(100)]
    public string? NewPassword { get; init; }

    public required bool IsActive { get; init; }
}

/// <summary>Represents an account visible to an administrator.</summary>
public sealed record AdminUserResponse(
    int Id,
    string StaffId,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    string? Phone,
    bool IsActive);

public class UserSummaryDto
{
    public int Id { get; set; }
    public string StaffId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    public UserSummaryDto User { get; set; } = new();
}
