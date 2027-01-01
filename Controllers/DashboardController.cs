using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("registrar/academic-years")]
    [Authorize(Roles = "registrar")]
    public async Task<ActionResult<RegistrarAcademicYearsDto>> GetRegistrarAcademicYears()
    {
        var academicYears = await _db.Students
            .AsNoTracking()
            .Where(s => s.AcademicYear != null && s.AcademicYear != "")
            .Select(s => s.AcademicYear!)
            .Distinct()
            .OrderByDescending(year => year)
            .ToListAsync();

        return Ok(new RegistrarAcademicYearsDto
        {
            AcademicYear = academicYears.FirstOrDefault(),
            AcademicYears = academicYears
        });
    }

    [HttpGet("stats")]
    [Authorize(Roles = "admin,director,accountant")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var students = await _db.Students
            .Select(s => new { s.PaymentStatus, s.EnrollmentStatus, s.TuitionFee })
            .ToListAsync(cancellationToken);

        var teachersCount = await _db.Teachers.CountAsync(cancellationToken);
        var totalCollected = await _db.StudentPayments
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        var paidCount = students.Count(s => string.Equals(s.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase));
        var partialCount = students.Count(s => string.Equals(s.PaymentStatus, "Partial", StringComparison.OrdinalIgnoreCase));
        var unpaidCount = students.Count(s =>
            string.IsNullOrWhiteSpace(s.PaymentStatus) ||
            string.Equals(s.PaymentStatus, "Unpaid", StringComparison.OrdinalIgnoreCase));
        var pendingEnrollmentCount = students.Count(s =>
            string.IsNullOrWhiteSpace(s.EnrollmentStatus) ||
            string.Equals(s.EnrollmentStatus, "Pending", StringComparison.OrdinalIgnoreCase));

        decimal totalTuition = 0;
        foreach (var s in students)
        {
            if (decimal.TryParse(s.TuitionFee, out var fee))
                totalTuition += fee;
        }

        return Ok(new
        {
            studentsCount = students.Count,
            teachersCount,
            attendanceRate = 93, // Placeholder until attendance module is added
            paidCount,
            partialCount,
            unpaidCount,
            pendingEnrollmentCount,
            totalTuition,
            totalCollected
        });
    }

    [HttpGet("registrar")]
    [Authorize(Roles = "registrar")]
    public async Task<ActionResult<RegistrarDashboardDto>> GetRegistrarDashboard(
        [FromQuery] string? academicYear,
        [FromQuery] string period = "month",
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 8)
    {
        var today = DateTime.UtcNow.Date;
        var periodKey = period.Trim().ToLowerInvariant();
        if (periodKey is not ("month" or "term" or "year"))
            return BadRequest(new { message = "Period must be month, term, or year." });

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        page = Math.Min(page, int.MaxValue / pageSize);
        if (search is { Length: > 100 })
            return BadRequest(new { message = "Search must be 100 characters or fewer." });

        var academicYears = await _db.Students
            .Where(s => s.AcademicYear != null && s.AcademicYear != "")
            .Select(s => s.AcademicYear!)
            .Distinct()
            .OrderByDescending(year => year)
            .ToListAsync();

        var currentAcademicYear = academicYears.FirstOrDefault();
        var selectedAcademicYear = string.IsNullOrWhiteSpace(academicYear)
            ? currentAcademicYear
            : academicYear.Trim();
        var filteredStudents = _db.Students.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(selectedAcademicYear))
            filteredStudents = filteredStudents.Where(s => s.AcademicYear == selectedAcademicYear);

        var rangeStart = periodKey switch
        {
            "month" => new DateTime(today.Year, today.Month, 1),
            "term" => today.AddDays(-83),
            _ => new DateTime(today.Year, 1, 1)
        };
        var rangeEnd = today.AddDays(1);
        var registrationsInPeriod = filteredStudents.Where(s =>
            s.CreatedAt >= rangeStart && s.CreatedAt < rangeEnd);

        var trendQuery = registrationsInPeriod
            .GroupBy(s => s.CreatedAt.Date)
            .Select(group => new { Date = group.Key, Count = group.Count() });
        var trendRows = await trendQuery.ToListAsync();

        var trendPoints = new List<RegistrarTrendPointDto>();
        if (periodKey == "year")
        {
            var monthlyCounts = trendRows
                .GroupBy(row => new { row.Date.Year, row.Date.Month })
                .ToDictionary(group => group.Key.Month, group => group.Sum(row => row.Count));
            for (var month = 1; month <= 12; month++)
            {
                trendPoints.Add(new RegistrarTrendPointDto
                {
                    Label = new DateTime(today.Year, month, 1).ToString("MMM"),
                    Count = monthlyCounts.GetValueOrDefault(month)
                });
            }
        }
        else if (periodKey == "term")
        {
            var weeklyCounts = trendRows
                .GroupBy(row => (int)Math.Floor((today - row.Date).TotalDays / 7))
                .ToDictionary(group => group.Key, group => group.Sum(row => row.Count));
            for (var week = 11; week >= 0; week--)
            {
                var weekStart = today.AddDays(-(week * 7 + 6));
                trendPoints.Add(new RegistrarTrendPointDto
                {
                    Label = weekStart.ToString("MMM d"),
                    Count = weeklyCounts.GetValueOrDefault(week)
                });
            }
        }
        else
        {
            var dailyCounts = trendRows.ToDictionary(row => row.Date, row => row.Count);
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
            for (var day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(today.Year, today.Month, day);
                trendPoints.Add(new RegistrarTrendPointDto
                {
                    Label = date.ToString("d"),
                    Count = dailyCounts.GetValueOrDefault(date)
                });
            }
        }

        var gradeDistribution = await filteredStudents
            .Where(s => s.Grade != null && s.Grade != "")
            .GroupBy(s => s.Grade!)
            .Select(group => new RegistrarGradeCountDto
            {
                Grade = group.Key,
                Count = group.Count()
            })
            .OrderBy(item => item.Grade)
            .ToListAsync();

        var searchedStudents = filteredStudents;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            searchedStudents = searchedStudents.Where(s =>
                s.StudentId.Contains(term) ||
                s.FullName.Contains(term) ||
                (s.Grade != null && s.Grade.Contains(term)) ||
                (s.Section != null && s.Section.Contains(term)));
        }

        var recentCount = await searchedStudents.CountAsync();
        var totalPages = (int)Math.Ceiling(recentCount / (double)pageSize);
        page = Math.Min(page, Math.Max(1, totalPages));
        var recentRegistrations = await searchedStudents
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new RegistrarRegistrationDto
            {
                Id = s.Id.ToString(),
                StudentId = s.StudentId,
                FullName = s.FullName,
                PhotoUrl = s.PhotoUrl,
                Grade = s.Grade,
                Section = s.Section,
                RegisteredAt = s.CreatedAt,
                Status = s.EnrollmentStatus == null || s.EnrollmentStatus == ""
                    ? "Pending"
                    : s.EnrollmentStatus
            })
            .ToListAsync();

        var classSectionCount = await filteredStudents
            .Where(s => s.Grade != null && s.Grade != "" &&
                        s.Section != null && s.Section != "")
            .Select(s => new { s.Grade, s.Section })
            .Distinct()
            .CountAsync();

        var pendingRegistrations = await filteredStudents.CountAsync(s =>
            s.EnrollmentStatus == null || s.EnrollmentStatus == "" ||
            s.EnrollmentStatus.ToLower() == "pending");
        var newAdmissions = await registrationsInPeriod.CountAsync(s =>
            s.AdmissionType == null || s.AdmissionType == "" ||
            s.AdmissionType.ToLower() == "new");
        var unassignedStudents = await filteredStudents.CountAsync(s =>
            s.Grade == null || s.Grade == "" ||
            s.Section == null || s.Section == "");

        return Ok(new RegistrarDashboardDto
        {
            AcademicYear = selectedAcademicYear,
            CurrentAcademicYear = currentAcademicYear,
            AcademicYears = academicYears,
            TotalStudents = await filteredStudents.CountAsync(),
            NewAdmissions = newAdmissions,
            PendingRegistrations = pendingRegistrations,
            ClassSectionCount = classSectionCount,
            UnassignedStudents = unassignedStudents,
            RecentRegistrationCount = recentCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            RegistrationTrend = trendPoints,
            GradeDistribution = gradeDistribution,
            RecentRegistrations = recentRegistrations
        });
    }
}
