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

public class RegisterRequestDto
{
    [Required]
    public string StaffId { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(admin|director|registrar|teacher|accountant|student)$", ErrorMessage = "Role must be admin, director, registrar, teacher, accountant, or student.")]
    public string Role { get; set; } = "accountant";

    public string? Phone { get; set; }
}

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
