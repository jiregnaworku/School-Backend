using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SchoolBackend.Models;

namespace SchoolBackend.Dtos;

public class CreateTeacherDto
{
    [Required]
    public string StaffId { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    public string? MiddleName { get; set; }

    [Required]
    public string LastName { get; set; } = string.Empty;

    public string? FullName { get; set; }
    public string? Dob { get; set; }
    public string? Gender { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Nationality { get; set; }
    public string? Qualifications { get; set; }
    public string? Subjects { get; set; }
    public string? HireDate { get; set; }
    public string? EmploymentType { get; set; }
    public string? Department { get; set; }
    public string? Photo { get; set; }
    public List<DocumentItemDto>? Documents { get; set; }
}

public class UpdateTeacherDto
{
    public string? StaffId { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }
    public string? Dob { get; set; }
    public string? Gender { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Nationality { get; set; }
    public string? Qualifications { get; set; }
    public string? Subjects { get; set; }
    public string? HireDate { get; set; }
    public string? EmploymentType { get; set; }
    public string? Department { get; set; }
    public string? Photo { get; set; }
    public List<DocumentItemDto>? Documents { get; set; }
}

public class TeacherResponseDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = string.Empty;

    public string StaffId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Dob { get; set; }
    public string? Gender { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Nationality { get; set; }
    public string? Qualifications { get; set; }
    public string? Subjects { get; set; }
    public string? HireDate { get; set; }
    public string? EmploymentType { get; set; }
    public string? Department { get; set; }
    public string? Photo { get; set; }
    public List<DocumentItemDto> Documents { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static TeacherResponseDto FromEntity(Teacher t) => new()
    {
        Id = t.Id.ToString(),
        StaffId = t.StaffId,
        FirstName = t.FirstName,
        MiddleName = t.MiddleName,
        LastName = t.LastName,
        FullName = t.FullName,
        Dob = t.Dob,
        Gender = t.Gender,
        Email = t.Email,
        Phone = t.Phone,
        Address = t.Address,
        Nationality = t.Nationality,
        Qualifications = t.Qualifications,
        Subjects = t.Subjects,
        HireDate = t.HireDate,
        EmploymentType = t.EmploymentType,
        Department = t.Department,
        Photo = t.Photo,
        Documents = t.Documents.Where(d => !d.IsDeleted).Select(d => new DocumentItemDto
        {
            Id = d.Id,
            Name = d.Name,
            FileName = d.FileName
        }).ToList(),
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt
    };
}
