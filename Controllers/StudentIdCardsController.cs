using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("registrar/id-cards")]
[Authorize(Roles = "registrar")]
public class StudentIdCardsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;

    public StudentIdCardsController(AppDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    [HttpGet("students")]
    public async Task<ActionResult<StudentIdCardPageDto>> GetStudents(
        [FromQuery] string? academicYear,
        [FromQuery] string? search,
        [FromQuery] string? grade,
        [FromQuery] string? section,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25)
    {
        if (academicYear is { Length: > 50 } || grade is { Length: > 50 } ||
            section is { Length: > 50 } || search is { Length: > 100 })
        {
            return BadRequest(new { message = "One or more filters exceed the allowed length." });
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Min(page, int.MaxValue / pageSize);

        var optionQuery = _db.Students.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(academicYear))
            optionQuery = optionQuery.Where(student => student.AcademicYear == academicYear.Trim());

        var grades = await optionQuery
            .Where(student => student.Grade != null && student.Grade != "")
            .Select(student => student.Grade!)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync();

        var sectionsQuery = optionQuery;
        if (!string.IsNullOrWhiteSpace(grade))
            sectionsQuery = sectionsQuery.Where(student => student.Grade == grade.Trim());
        var sections = await sectionsQuery
            .Where(student => student.Section != null && student.Section != "")
            .Select(student => student.Section!)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync();

        var filtered = optionQuery;
        if (!string.IsNullOrWhiteSpace(grade))
            filtered = filtered.Where(student => student.Grade == grade.Trim());
        if (!string.IsNullOrWhiteSpace(section))
            filtered = filtered.Where(student => student.Section == section.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();
            filtered = filtered.Where(student =>
                student.StudentId.Contains(searchTerm) ||
                student.FullName.Contains(searchTerm));
        }

        var totalCount = await filtered.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Min(page, totalPages);

        var students = await (
            from student in filtered
            join metadata in _db.StudentIdCardMetadata.AsNoTracking()
                on student.Id equals metadata.StudentDbId into metadataRows
            from metadata in metadataRows.DefaultIfEmpty()
            orderby student.FullName, student.StudentId
            select new StudentIdCardListItemDto
            {
                StudentId = student.StudentId,
                FullName = student.FullName,
                PhotoUrl = student.PhotoUrl,
                Grade = student.Grade,
                Section = student.Section,
                AcademicYear = student.AcademicYear,
                EnrollmentStatus = student.EnrollmentStatus,
                GenerationCount = metadata == null ? 0 : metadata.GenerationCount,
                ReprintCount = metadata == null ? 0 : metadata.ReprintCount,
                LastGeneratedAtUtc = metadata == null ? null : metadata.LastGeneratedAtUtc,
                NeedsRegeneration = metadata == null ||
                    metadata.LastGeneratedAtUtc == null ||
                    metadata.LastGeneratedAtUtc < student.UpdatedAt
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new StudentIdCardPageDto
        {
            Students = students,
            Grades = grades,
            Sections = sections,
            School = GetSchoolDetails(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        });
    }

    [HttpPost("preview")]
    public async Task<ActionResult<List<StudentIdCardPreviewDto>>> PreviewCards(
        [FromBody] StudentIdCardPreviewRequest request)
    {
        var requestedIds = request.StudentIds.Select(id => id?.Trim() ?? string.Empty).ToArray();
        if (requestedIds.Any(string.IsNullOrWhiteSpace) ||
            requestedIds.Any(id => id.Length > 60) ||
            requestedIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() != requestedIds.Length)
        {
            return BadRequest(new { message = "Student IDs must be unique, non-empty, and no longer than 60 characters." });
        }

        var students = await _db.Students
            .AsNoTracking()
            .Where(student => requestedIds.Contains(student.StudentId))
            .Select(student => new CardStudentRecord
            {
                Id = student.Id,
                StudentId = student.StudentId,
                FullName = student.FullName,
                PhotoUrl = student.PhotoUrl,
                Grade = student.Grade,
                Section = student.Section,
                AcademicYear = student.AcademicYear,
                EnrollmentStatus = student.EnrollmentStatus,
                HouseNumber = request.IncludeResidentialAddress ? student.HouseNumber : null,
                Kebele = request.IncludeResidentialAddress ? student.Kebele : null,
                Woreda = request.IncludeResidentialAddress ? student.Woreda : null,
                SubCity = request.IncludeResidentialAddress ? student.SubCity : null,
                City = request.IncludeResidentialAddress ? student.City : null,
                Region = request.IncludeResidentialAddress ? student.Region : null,
                Country = request.IncludeResidentialAddress ? student.Country : null,
                Landmark = request.IncludeResidentialAddress ? student.Landmark : null
            })
            .ToListAsync();
        if (students.Count != requestedIds.Length)
            return NotFound(new { message = "One or more selected students no longer exist. Refresh the list and try again." });

        var studentsById = students.ToDictionary(student => student.StudentId, StringComparer.OrdinalIgnoreCase);
        var studentDbIds = students.Select(student => student.Id).ToArray();
        var emergencyContacts = request.IncludeEmergencyContact
            ? await _db.Guardians
                .AsNoTracking()
                .Where(guardian =>
                    studentDbIds.Contains(guardian.StudentDbId) &&
                    guardian.FullName.Trim() != "" && guardian.Phone.Trim() != "")
                .OrderBy(guardian => guardian.DbId)
                .Select(guardian => new CardEmergencyContact
                {
                    StudentDbId = guardian.StudentDbId,
                    FullName = guardian.FullName,
                    Relationship = guardian.Relationship,
                    Phone = guardian.Phone
                })
                .ToListAsync()
            : new List<CardEmergencyContact>();
        var contactsByStudent = emergencyContacts
            .GroupBy(contact => contact.StudentDbId)
            .ToDictionary(group => group.Key, group => group.First());
        var cardData = new List<(CardStudentRecord Student, StudentIdCardMetadata Metadata)>(requestedIds.Length);
        await using var transaction = await _db.Database.BeginTransactionAsync();

        foreach (var studentId in requestedIds)
        {
            var student = studentsById[studentId];
            var metadata = await _db.StudentIdCardMetadata
                .FirstOrDefaultAsync(item => item.StudentDbId == student.Id);
            if (metadata is null)
            {
                metadata = new StudentIdCardMetadata
                {
                    StudentDbId = student.Id,
                    VerificationToken = CreateVerificationToken()
                };
                _db.StudentIdCardMetadata.Add(metadata);
            }

            cardData.Add((student, metadata));
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var school = GetSchoolDetails();
        var verificationBaseUrl = GetPublicBaseUrl();
        var previews = cardData.Select(item =>
        {
            var student = item.Student;
            var metadata = item.Metadata;
            contactsByStudent.TryGetValue(student.Id, out var emergencyContact);

            return new StudentIdCardPreviewDto
            {
                StudentId = student.StudentId,
                FullName = student.FullName,
                PhotoUrl = student.PhotoUrl,
                Grade = student.Grade,
                Section = student.Section,
                AcademicYear = student.AcademicYear,
                EnrollmentStatus = student.EnrollmentStatus,
                ResidentialAddress = request.IncludeResidentialAddress
                    ? FormatAddress(student)
                    : null,
                EmergencyContactName = emergencyContact?.FullName,
                EmergencyContactRelationship = emergencyContact?.Relationship,
                EmergencyContactPhone = emergencyContact?.Phone,
                VerificationUrl = $"{verificationBaseUrl}/verify/student/{metadata.VerificationToken}",
                School = school
            };
        }).ToList();

        return Ok(previews);
    }

    [HttpPost("print-records")]
    public async Task<IActionResult> RecordGeneration([FromBody] StudentIdCardPrintRequest request)
    {
        var requestedIds = request.StudentIds.Select(id => id?.Trim() ?? string.Empty).ToArray();
        if (requestedIds.Any(string.IsNullOrWhiteSpace) ||
            requestedIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() != requestedIds.Length)
        {
            return BadRequest(new { message = "Student IDs must be unique and non-empty." });
        }

        var students = await _db.Students
            .Where(student => requestedIds.Contains(student.StudentId))
            .Select(student => new { student.Id, student.StudentId })
            .ToListAsync();
        if (students.Count != requestedIds.Length)
            return NotFound(new { message = "One or more selected students no longer exist." });

        var studentDbIds = students.Select(student => student.Id).ToArray();
        var metadataRows = await _db.StudentIdCardMetadata
            .Where(metadata => studentDbIds.Contains(metadata.StudentDbId))
            .ToListAsync();
        if (metadataRows.Count != requestedIds.Length)
            return Conflict(new { message = "Preview the selected cards before generating or printing them." });

        var now = DateTime.UtcNow;
        foreach (var metadata in metadataRows)
        {
            if (metadata.FirstGeneratedAtUtc is null)
                metadata.FirstGeneratedAtUtc = now;
            else
                metadata.ReprintCount++;

            metadata.GenerationCount++;
            metadata.LastGeneratedAtUtc = now;
            if (request.Action == "print")
                metadata.LastPrintedAtUtc = now;
        }

        await _db.SaveChangesAsync();
        return Ok(new { recorded = metadataRows.Count, action = request.Action });
    }

    [AllowAnonymous]
    [HttpGet("~/public/verify/student/{token}")]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<ActionResult<PublicStudentVerificationDto>> VerifyStudent(string token)
    {
        if (token.Length != 64 || token.Any(character =>
                !(character is >= '0' and <= '9' or >= 'a' and <= 'f')))
        {
            return NotFound();
        }

        var student = await (
            from metadata in _db.StudentIdCardMetadata.AsNoTracking()
            join record in _db.Students.AsNoTracking()
                on metadata.StudentDbId equals record.Id
            where metadata.VerificationToken == token
            select new
            {
                record.StudentId,
                record.FullName,
                record.PhotoUrl,
                record.Grade,
                record.Section,
                record.EnrollmentStatus
            })
            .FirstOrDefaultAsync();

        if (student is null)
            return NotFound();

        var exposePhoto = _configuration.GetValue("School:ExposeStudentPhotoOnPublicVerification", false);
        return Ok(new PublicStudentVerificationDto
        {
            School = GetSchoolDetails(),
            StudentId = student.StudentId,
            FullName = student.FullName,
            PhotoUrl = exposePhoto ? student.PhotoUrl : null,
            Grade = student.Grade,
            Section = student.Section,
            Status = VerificationStatus(student.EnrollmentStatus)
        });
    }

    private StudentIdCardSchoolDto GetSchoolDetails() => new()
    {
        BrandName = NullIfEmpty(_configuration["School:BrandName"]) ?? "SchoolOS",
        Name = NullIfEmpty(_configuration["School:Name"]),
        Address = NullIfEmpty(_configuration["School:Address"]),
        Phone = NullIfEmpty(_configuration["School:Phone"]),
        LogoUrl = NullIfEmpty(_configuration["School:LogoUrl"]),
        Tagline = NullIfEmpty(_configuration["School:Tagline"])
    };

    private string GetPublicBaseUrl()
    {
        var baseUrl = NullIfEmpty(_configuration["School:PublicBaseUrl"]);
        if (baseUrl is null)
        {
            baseUrl = _configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?.FirstOrDefault();
        }

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "Configure School:PublicBaseUrl or Cors:AllowedOrigins with the public frontend URL.");
        }

        return baseUrl!.TrimEnd('/');
    }

    private static string CreateVerificationToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    }

    private static string? FormatAddress(CardStudentRecord student)
    {
        var address = new[]
        {
            student.HouseNumber,
            student.Kebele,
            student.Woreda,
            student.SubCity,
            student.City,
            student.Region,
            student.Country,
            student.Landmark
        }.Where(value => !string.IsNullOrWhiteSpace(value));

        var formatted = string.Join(", ", address);
        return string.IsNullOrWhiteSpace(formatted) ? null : formatted;
    }

    private sealed class CardStudentRecord
    {
        public int Id { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }
        public string? Grade { get; set; }
        public string? Section { get; set; }
        public string? AcademicYear { get; set; }
        public string? EnrollmentStatus { get; set; }
        public string? HouseNumber { get; set; }
        public string? Kebele { get; set; }
        public string? Woreda { get; set; }
        public string? SubCity { get; set; }
        public string? City { get; set; }
        public string? Region { get; set; }
        public string? Country { get; set; }
        public string? Landmark { get; set; }
    }

    private sealed class CardEmergencyContact
    {
        public int StudentDbId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Relationship { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
    }

    private static string VerificationStatus(string? enrollmentStatus)
    {
        var status = enrollmentStatus?.Trim().ToLowerInvariant();
        if (status is "active" or "enrolled")
            return "Active Student";
        if (status is "graduated" or "transferred" or "withdrawn" or "expelled" or "completed")
            return "No Longer Enrolled";
        return "Inactive Student";
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
