using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("students")]
[Authorize]
public class StudentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public StudentsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<StudentResponseDto>>> GetAll()
    {
        var students = await _db.Students
            .Include(s => s.Guardians)
            .Include(s => s.Documents)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        var includeFinancialInformation = !User.IsInRole("registrar");
        return Ok(students
            .Select(student => StudentResponseDto.FromEntity(student, includeFinancialInformation))
            .ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<StudentResponseDto>> GetById(string id)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Student not found" });

        var student = await _db.Students
            .Include(s => s.Guardians)
            .Include(s => s.Documents)
            .FirstOrDefaultAsync(s => s.Id == dbId);

        if (student is null)
            return NotFound(new { message = "Student not found" });

        return Ok(StudentResponseDto.FromEntity(student, !User.IsInRole("registrar")));
    }

    [HttpGet("student-id/{studentId}")]
    public async Task<ActionResult<StudentResponseDto>> GetByStudentId(string studentId)
    {
        var student = await _db.Students
            .Include(s => s.Guardians)
            .Include(s => s.Documents)
            .FirstOrDefaultAsync(s => s.StudentId == studentId);

        if (student is null)
            return NotFound(new { message = "Student not found" });

        return Ok(StudentResponseDto.FromEntity(student, !User.IsInRole("registrar")));
    }

    [HttpPost]
    [Authorize(Roles = "admin,director,registrar")]
    public async Task<ActionResult<StudentResponseDto>> Create([FromBody] CreateStudentDto dto)
    {
        if (User.IsInRole("registrar") &&
            (!string.IsNullOrWhiteSpace(dto.FeeCategory) ||
             !string.IsNullOrWhiteSpace(dto.RegistrationFee) ||
             !string.IsNullOrWhiteSpace(dto.TuitionFee) ||
             !string.IsNullOrWhiteSpace(dto.PaymentStatus)))
        {
            return Forbid();
        }

        var studentId = dto.StudentId.Trim();
        if (await _db.Students.AnyAsync(s => s.StudentId == studentId))
            return Conflict(new { message = $"Student with ID '{studentId}' already exists." });

        var student = new Student
        {
            StudentId = studentId,
            FirstName = dto.FirstName,
            MiddleName = dto.MiddleName,
            LastName = dto.LastName,
            FullName = dto.FullName,
            Dob = dto.Dob,
            Age = dto.Age,
            Gender = dto.Gender,
            Nationality = dto.Nationality,
            PlaceOfBirth = dto.PlaceOfBirth,
            MotherTongue = dto.MotherTongue,
            Religion = dto.Religion,
            PhotoFileName = dto.PhotoFileName,
            PhotoUrl = dto.PhotoUrl,
            PhotoPublicId = dto.PhotoPublicId,
            FaydaId = dto.FaydaId,
            AcademicYear = dto.AcademicYear,
            Branch = dto.Branch,
            EducationLevel = dto.EducationLevel,
            ProgramType = dto.ProgramType,
            Grade = dto.Grade,
            Section = dto.Section,
            AdmissionType = dto.AdmissionType,
            EnrollmentStatus = dto.EnrollmentStatus,
            AdmissionDate = dto.AdmissionDate,
            PreviousSchool = dto.PreviousSchool,
            TransferCertFileName = dto.TransferCertFileName,
            Country = dto.Country,
            Region = dto.Region,
            City = dto.City,
            SubCity = dto.SubCity,
            Woreda = dto.Woreda,
            Kebele = dto.Kebele,
            HouseNumber = dto.HouseNumber,
            Landmark = dto.Landmark,
            PreviousGrade = dto.PreviousGrade,
            PreviousYear = dto.PreviousYear,
            AverageScore = dto.AverageScore,
            ReportCardFileName = dto.ReportCardFileName,
            FeeCategory = User.IsInRole("registrar") ? null : dto.FeeCategory,
            RegistrationFee = User.IsInRole("registrar") ? null : dto.RegistrationFee,
            TuitionFee = User.IsInRole("registrar") ? null : dto.TuitionFee,
            PaymentStatus = User.IsInRole("registrar") ? null : dto.PaymentStatus,
            Guardians = dto.Guardians.Select(MapGuardian).ToList(),
            Documents = dto.Documents.Select(MapDocument).ToList(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Students.Add(student);
        await _db.SaveChangesAsync();

        var result = StudentResponseDto.FromEntity(student, !User.IsInRole("registrar"));
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPatch("{id}")]
    [Authorize(Roles = "admin,director,registrar")]
    public async Task<ActionResult<StudentResponseDto>> Update(string id, [FromBody] UpdateStudentDto dto)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Student not found" });

        var student = await _db.Students
            .Include(s => s.Guardians)
            .Include(s => s.Documents)
            .FirstOrDefaultAsync(s => s.Id == dbId);

        if (student is null)
            return NotFound(new { message = "Student not found" });

        if (User.IsInRole("registrar") &&
            ((dto.FeeCategory is not null && dto.FeeCategory != student.FeeCategory) ||
             (dto.RegistrationFee is not null && dto.RegistrationFee != student.RegistrationFee) ||
             (dto.TuitionFee is not null && dto.TuitionFee != student.TuitionFee) ||
             (dto.PaymentStatus is not null && dto.PaymentStatus != student.PaymentStatus)))
        {
            return Forbid();
        }

        if (dto.StudentId is not null && dto.StudentId.Trim() != student.StudentId)
        {
            var newStudentId = dto.StudentId.Trim();
            if (await _db.Students.AnyAsync(s => s.StudentId == newStudentId && s.Id != dbId))
                return Conflict(new { message = $"Student with ID '{newStudentId}' already exists." });
            student.StudentId = newStudentId;
        }

        if (dto.FirstName is not null) student.FirstName = dto.FirstName;
        if (dto.MiddleName is not null) student.MiddleName = dto.MiddleName;
        if (dto.LastName is not null) student.LastName = dto.LastName;
        if (dto.FullName is not null) student.FullName = dto.FullName;
        if (dto.Dob is not null) student.Dob = dto.Dob;
        if (dto.Age.HasValue) student.Age = dto.Age;
        if (dto.Gender is not null) student.Gender = dto.Gender;
        if (dto.Nationality is not null) student.Nationality = dto.Nationality;
        if (dto.PlaceOfBirth is not null) student.PlaceOfBirth = dto.PlaceOfBirth;
        if (dto.MotherTongue is not null) student.MotherTongue = dto.MotherTongue;
        if (dto.Religion is not null) student.Religion = dto.Religion;
        if (dto.PhotoFileName is not null) student.PhotoFileName = dto.PhotoFileName;
        if (dto.PhotoUrl is not null) student.PhotoUrl = dto.PhotoUrl;
        if (dto.PhotoPublicId is not null) student.PhotoPublicId = dto.PhotoPublicId;
        if (dto.FaydaId is not null) student.FaydaId = dto.FaydaId;

        if (dto.AcademicYear is not null) student.AcademicYear = dto.AcademicYear;
        if (dto.Branch is not null) student.Branch = dto.Branch;
        if (dto.EducationLevel is not null) student.EducationLevel = dto.EducationLevel;
        if (dto.ProgramType is not null) student.ProgramType = dto.ProgramType;
        if (dto.Grade is not null) student.Grade = dto.Grade;
        if (dto.Section is not null) student.Section = dto.Section;
        if (dto.AdmissionType is not null) student.AdmissionType = dto.AdmissionType;
        if (dto.EnrollmentStatus is not null) student.EnrollmentStatus = dto.EnrollmentStatus;
        if (dto.AdmissionDate is not null) student.AdmissionDate = dto.AdmissionDate;
        if (dto.PreviousSchool is not null) student.PreviousSchool = dto.PreviousSchool;
        if (dto.TransferCertFileName is not null) student.TransferCertFileName = dto.TransferCertFileName;

        if (dto.Country is not null) student.Country = dto.Country;
        if (dto.Region is not null) student.Region = dto.Region;
        if (dto.City is not null) student.City = dto.City;
        if (dto.SubCity is not null) student.SubCity = dto.SubCity;
        if (dto.Woreda is not null) student.Woreda = dto.Woreda;
        if (dto.Kebele is not null) student.Kebele = dto.Kebele;
        if (dto.HouseNumber is not null) student.HouseNumber = dto.HouseNumber;
        if (dto.Landmark is not null) student.Landmark = dto.Landmark;

        if (dto.PreviousGrade is not null) student.PreviousGrade = dto.PreviousGrade;
        if (dto.PreviousYear is not null) student.PreviousYear = dto.PreviousYear;
        if (dto.AverageScore is not null) student.AverageScore = dto.AverageScore;
        if (dto.ReportCardFileName is not null) student.ReportCardFileName = dto.ReportCardFileName;

        if (dto.FeeCategory is not null) student.FeeCategory = dto.FeeCategory;
        if (dto.RegistrationFee is not null) student.RegistrationFee = dto.RegistrationFee;
        if (dto.TuitionFee is not null) student.TuitionFee = dto.TuitionFee;
        if (dto.PaymentStatus is not null) student.PaymentStatus = dto.PaymentStatus;

        if (dto.Guardians is not null)
        {
            _db.Guardians.RemoveRange(student.Guardians);
            student.Guardians = dto.Guardians.Select(MapGuardian).ToList();
        }

        if (dto.Documents is not null)
        {
            _db.StudentDocuments.RemoveRange(student.Documents);
            student.Documents = dto.Documents.Select(MapDocument).ToList();
        }

        student.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(StudentResponseDto.FromEntity(student, !User.IsInRole("registrar")));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin,director")]
    public async Task<IActionResult> Delete(string id)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Student not found" });

        var student = await _db.Students.FindAsync(dbId);
        if (student is null)
            return NotFound(new { message = "Student not found" });

        _db.Students.Remove(student);
        await _db.SaveChangesAsync();

        return Ok(new { deleted = true });
    }

    [HttpPatch("{id}/payment")]
    [Authorize(Roles = "admin,director,accountant")]
    public async Task<ActionResult<StudentResponseDto>> UpdatePayment(string id, [FromBody] UpdateStudentPaymentDto dto)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Student not found" });

        var student = await _db.Students
            .Include(s => s.Guardians)
            .Include(s => s.Documents)
            .FirstOrDefaultAsync(s => s.Id == dbId);

        if (student is null)
            return NotFound(new { message = "Student not found" });

        if (dto.FeeCategory is not null) student.FeeCategory = dto.FeeCategory;
        if (dto.RegistrationFee is not null) student.RegistrationFee = dto.RegistrationFee;
        if (dto.TuitionFee is not null) student.TuitionFee = dto.TuitionFee;
        if (dto.PaymentStatus is not null) student.PaymentStatus = dto.PaymentStatus;
        student.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(StudentResponseDto.FromEntity(student));
    }

    private static Guardian MapGuardian(GuardianDto g) => new()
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
    };

    private static StudentDocument MapDocument(DocumentItemDto d) => new()
    {
        Id = d.Id,
        Name = d.Name,
        FileName = d.FileName
    };
}
