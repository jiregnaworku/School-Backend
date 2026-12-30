using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SchoolBackend.Models;

namespace SchoolBackend.Dtos;

public class GuardianDto
{
    [Required]
    public string Id { get; set; } = string.Empty;

    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string Relationship { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    public string? AltPhone { get; set; }
    public string? Email { get; set; }
    public string? NationalId { get; set; }
    public string? Occupation { get; set; }
    public string? Employer { get; set; }
}

public class DocumentItemDto
{
    [Required]
    public string Id { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? FileName { get; set; }
}

public class CreateStudentDto
{
    [Required]
    public string StudentId { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    public string? MiddleName { get; set; }

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public string Dob { get; set; } = string.Empty;

    public int? Age { get; set; }

    [Required]
    public string Gender { get; set; } = string.Empty;

    public string? Nationality { get; set; }
    public string? PlaceOfBirth { get; set; }
    public string? MotherTongue { get; set; }
    public string? Religion { get; set; }
    public string? PhotoFileName { get; set; }
    public string? PhotoUrl { get; set; }
    public string? PhotoPublicId { get; set; }
    public string? FaydaId { get; set; }

    public string? AcademicYear { get; set; }
    public string? Branch { get; set; }
    public string? EducationLevel { get; set; }
    public string? ProgramType { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public string? AdmissionType { get; set; }
    public string? EnrollmentStatus { get; set; }
    public string? AdmissionDate { get; set; }
    public string? PreviousSchool { get; set; }
    public string? TransferCertFileName { get; set; }

    public List<GuardianDto> Guardians { get; set; } = new();

    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? HouseNumber { get; set; }
    public string? Landmark { get; set; }

    public string? PreviousGrade { get; set; }
    public string? PreviousYear { get; set; }
    public string? AverageScore { get; set; }
    public string? ReportCardFileName { get; set; }

    public List<DocumentItemDto> Documents { get; set; } = new();

    public string? FeeCategory { get; set; }
    public string? RegistrationFee { get; set; }
    public string? TuitionFee { get; set; }
    public string? PaymentStatus { get; set; }
}

public class UpdateStudentDto
{
    public string? StudentId { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }
    public string? Dob { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
    public string? PlaceOfBirth { get; set; }
    public string? MotherTongue { get; set; }
    public string? Religion { get; set; }
    public string? PhotoFileName { get; set; }
    public string? PhotoUrl { get; set; }
    public string? PhotoPublicId { get; set; }
    public string? FaydaId { get; set; }

    public string? AcademicYear { get; set; }
    public string? Branch { get; set; }
    public string? EducationLevel { get; set; }
    public string? ProgramType { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public string? AdmissionType { get; set; }
    public string? EnrollmentStatus { get; set; }
    public string? AdmissionDate { get; set; }
    public string? PreviousSchool { get; set; }
    public string? TransferCertFileName { get; set; }

    public List<GuardianDto>? Guardians { get; set; }

    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? HouseNumber { get; set; }
    public string? Landmark { get; set; }

    public string? PreviousGrade { get; set; }
    public string? PreviousYear { get; set; }
    public string? AverageScore { get; set; }
    public string? ReportCardFileName { get; set; }

    public List<DocumentItemDto>? Documents { get; set; }

    public string? FeeCategory { get; set; }
    public string? RegistrationFee { get; set; }
    public string? TuitionFee { get; set; }
    public string? PaymentStatus { get; set; }
}

public class UpdateStudentPaymentDto
{
    public string? FeeCategory { get; set; }
    public string? RegistrationFee { get; set; }
    public string? TuitionFee { get; set; }
    public string? PaymentStatus { get; set; }
}

public class StudentResponseDto
{
    [JsonPropertyName("_id")]
    public string Id { get; set; } = string.Empty;

    public string StudentId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Dob { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? Nationality { get; set; }
    public string? PlaceOfBirth { get; set; }
    public string? MotherTongue { get; set; }
    public string? Religion { get; set; }
    public string? PhotoFileName { get; set; }
    public string? PhotoUrl { get; set; }
    public string? PhotoPublicId { get; set; }
    public string? FaydaId { get; set; }

    public string? AcademicYear { get; set; }
    public string? Branch { get; set; }
    public string? EducationLevel { get; set; }
    public string? ProgramType { get; set; }
    public string? Grade { get; set; }
    public string? Section { get; set; }
    public string? AdmissionType { get; set; }
    public string? EnrollmentStatus { get; set; }
    public string? AdmissionDate { get; set; }
    public string? PreviousSchool { get; set; }
    public string? TransferCertFileName { get; set; }

    public List<GuardianDto> Guardians { get; set; } = new();

    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? SubCity { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? HouseNumber { get; set; }
    public string? Landmark { get; set; }

    public string? PreviousGrade { get; set; }
    public string? PreviousYear { get; set; }
    public string? AverageScore { get; set; }
    public string? ReportCardFileName { get; set; }

    public List<DocumentItemDto> Documents { get; set; } = new();

    public string? FeeCategory { get; set; }
    public string? RegistrationFee { get; set; }
    public string? TuitionFee { get; set; }
    public string? PaymentStatus { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static StudentResponseDto FromEntity(Student s, bool includeFinancialInformation = true) => new()
    {
        Id = s.Id.ToString(),
        StudentId = s.StudentId,
        FirstName = s.FirstName,
        MiddleName = s.MiddleName,
        LastName = s.LastName,
        FullName = s.FullName,
        Dob = s.Dob,
        Age = s.Age,
        Gender = s.Gender,
        Nationality = s.Nationality,
        PlaceOfBirth = s.PlaceOfBirth,
        MotherTongue = s.MotherTongue,
        Religion = s.Religion,
        PhotoFileName = s.PhotoFileName,
        PhotoUrl = s.PhotoUrl,
        PhotoPublicId = s.PhotoPublicId,
        FaydaId = s.FaydaId,
        AcademicYear = s.AcademicYear,
        Branch = s.Branch,
        EducationLevel = s.EducationLevel,
        ProgramType = s.ProgramType,
        Grade = s.Grade,
        Section = s.Section,
        AdmissionType = s.AdmissionType,
        EnrollmentStatus = s.EnrollmentStatus,
        AdmissionDate = s.AdmissionDate,
        PreviousSchool = s.PreviousSchool,
        TransferCertFileName = s.TransferCertFileName,
        Guardians = s.Guardians.Select(g => new GuardianDto
        {
            Id = g.Id,
            FullName = g.FullName,
            Relationship = g.Relationship,
            Phone = g.Phone,
            AltPhone = g.AltPhone,
            Email = g.Email,
            NationalId = g.NationalId,
            Occupation = g.Occupation,
            Employer = g.Employer
        }).ToList(),
        Country = s.Country,
        Region = s.Region,
        City = s.City,
        SubCity = s.SubCity,
        Woreda = s.Woreda,
        Kebele = s.Kebele,
        HouseNumber = s.HouseNumber,
        Landmark = s.Landmark,
        PreviousGrade = s.PreviousGrade,
        PreviousYear = s.PreviousYear,
        AverageScore = s.AverageScore,
        ReportCardFileName = s.ReportCardFileName,
        Documents = s.Documents.Select(d => new DocumentItemDto
        {
            Id = d.Id,
            Name = d.Name,
            FileName = d.FileName
        }).ToList(),
        FeeCategory = includeFinancialInformation ? s.FeeCategory : null,
        RegistrationFee = includeFinancialInformation ? s.RegistrationFee : null,
        TuitionFee = includeFinancialInformation ? s.TuitionFee : null,
        PaymentStatus = includeFinancialInformation ? s.PaymentStatus : null,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
