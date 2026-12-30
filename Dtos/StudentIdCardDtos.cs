using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Dtos;

public class StudentIdCardPageDto
{
    public List<StudentIdCardListItemDto> Students { get; set; } = new();
    public List<string> Grades { get; set; } = new();
    public List<string> Sections { get; set; } = new();
    public StudentIdCardSchoolDto School { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}

public class StudentIdCardListItemDto
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public string? AcademicYear { get; set; }
    public string? EnrollmentStatus { get; set; }
    public int GenerationCount { get; set; }
    public int ReprintCount { get; set; }
    public DateTime? LastGeneratedAtUtc { get; set; }
    public bool NeedsRegeneration { get; set; }
}

public class StudentIdCardPreviewRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public List<string> StudentIds { get; set; } = new();

    public bool IncludeResidentialAddress { get; set; }

    public bool IncludeEmergencyContact { get; set; }
}

public class StudentIdCardPreviewDto
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public string? AcademicYear { get; set; }
    public string? EnrollmentStatus { get; set; }
    public string? ResidentialAddress { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactRelationship { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string VerificationUrl { get; set; } = string.Empty;
    public StudentIdCardSchoolDto School { get; set; } = new();
}

public class StudentIdCardPrintRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public List<string> StudentIds { get; set; } = new();

    [Required]
    [RegularExpression("^(download|print)$")]
    public string Action { get; set; } = "download";
}

public class StudentIdCardSchoolDto
{
    public string BrandName { get; set; } = "SchoolOS";
    public string? Name { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? LogoUrl { get; set; }
    public string? Tagline { get; set; }
}

public class PublicStudentVerificationDto
{
    public StudentIdCardSchoolDto School { get; set; } = new();
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public string Status { get; set; } = string.Empty;
}
