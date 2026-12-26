using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;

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

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var students = await _db.Students
            .Select(s => new { s.PaymentStatus, s.EnrollmentStatus, s.TuitionFee })
            .ToListAsync();

        var teachersCount = await _db.Teachers.CountAsync();

        var paidCount = students.Count(s => string.Equals(s.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase));
        var partialCount = students.Count(s => string.Equals(s.PaymentStatus, "Partial", StringComparison.OrdinalIgnoreCase));
        var unpaidCount = students.Count(s => string.Equals(s.PaymentStatus, "Unpaid", StringComparison.OrdinalIgnoreCase));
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
            totalTuition
        });
    }
}
