using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public class Teacher : ISoftDeletable
{
    public int Id { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    [Required]
    [MaxLength(60)]
    public string StaffId { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? MiddleName { get; set; }

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? FullName { get; set; }

    [MaxLength(30)]
    public string? Dob { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? Nationality { get; set; }

    [MaxLength(1000)]
    public string? Qualifications { get; set; }

    [MaxLength(500)]
    public string? Subjects { get; set; }

    [MaxLength(30)]
    public string? HireDate { get; set; }

    [MaxLength(50)]
    public string? EmploymentType { get; set; }

    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(500)]
    public string? Photo { get; set; }

    public List<TeacherDocument> Documents { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class TeacherDocument : ISoftDeletable
{
    public int DbId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    [Required]
    [MaxLength(100)]
    public string Id { get; set; } = string.Empty;

    public int TeacherDbId { get; set; }

    public Teacher? Teacher { get; set; }

    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? FileName { get; set; }
}
