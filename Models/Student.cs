using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public class Student : ISoftDeletable
{
    public int Id { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    [Required]
    [MaxLength(60)]
    public string StudentId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? MiddleName { get; set; }

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Dob { get; set; } = string.Empty;

    public int? Age { get; set; }

    [Required]
    [MaxLength(20)]
    public string Gender { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Nationality { get; set; }

    [MaxLength(150)]
    public string? PlaceOfBirth { get; set; }

    [MaxLength(100)]
    public string? MotherTongue { get; set; }

    [MaxLength(100)]
    public string? Religion { get; set; }

    [MaxLength(255)]
    public string? PhotoFileName { get; set; }

    [MaxLength(500)]
    public string? PhotoUrl { get; set; }

    [MaxLength(255)]
    public string? PhotoPublicId { get; set; }

    [MaxLength(100)]
    public string? FaydaId { get; set; }

    // Enrollment details
    [MaxLength(50)]
    public string? AcademicYear { get; set; }

    [MaxLength(100)]
    public string? Branch { get; set; }

    [MaxLength(100)]
    public string? EducationLevel { get; set; }

    [MaxLength(100)]
    public string? ProgramType { get; set; }

    [MaxLength(50)]
    public string? Grade { get; set; }

    [MaxLength(50)]
    public string? Section { get; set; }

    [MaxLength(50)]
    public string? AdmissionType { get; set; }

    [MaxLength(50)]
    public string? EnrollmentStatus { get; set; }

    [MaxLength(30)]
    public string? AdmissionDate { get; set; }

    [MaxLength(200)]
    public string? PreviousSchool { get; set; }

    [MaxLength(255)]
    public string? TransferCertFileName { get; set; }

    // Address
    [MaxLength(100)]
    public string? Country { get; set; }

    [MaxLength(100)]
    public string? Region { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? SubCity { get; set; }

    [MaxLength(100)]
    public string? Woreda { get; set; }

    [MaxLength(100)]
    public string? Kebele { get; set; }

    [MaxLength(50)]
    public string? HouseNumber { get; set; }

    [MaxLength(200)]
    public string? Landmark { get; set; }

    // Academic background
    [MaxLength(50)]
    public string? PreviousGrade { get; set; }

    [MaxLength(30)]
    public string? PreviousYear { get; set; }

    [MaxLength(30)]
    public string? AverageScore { get; set; }

    [MaxLength(255)]
    public string? ReportCardFileName { get; set; }

    // Financial info
    [MaxLength(100)]
    public string? FeeCategory { get; set; }

    [MaxLength(50)]
    public string? RegistrationFee { get; set; }

    [MaxLength(50)]
    public string? TuitionFee { get; set; }

    [MaxLength(50)]
    public string? PaymentStatus { get; set; }

    // Child collections
    public List<Guardian> Guardians { get; set; } = new();

    public List<StudentDocument> Documents { get; set; } = new();

    public List<StudentPayment> Payments { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Guardian : ISoftDeletable
{
    public int DbId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    [Required]
    [MaxLength(100)]
    public string Id { get; set; } = string.Empty;

    public int StudentDbId { get; set; }

    public Student? Student { get; set; }

    [Required]
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Relationship { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? AltPhone { get; set; }

    [MaxLength(150)]
    public string? Email { get; set; }

    [MaxLength(100)]
    public string? NationalId { get; set; }

    [MaxLength(150)]
    public string? Occupation { get; set; }

    [MaxLength(150)]
    public string? Employer { get; set; }
}

public class StudentDocument : ISoftDeletable
{
    public int DbId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    [Required]
    [MaxLength(100)]
    public string Id { get; set; } = string.Empty;

    public int StudentDbId { get; set; }

    public Student? Student { get; set; }

    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? FileName { get; set; }
}
