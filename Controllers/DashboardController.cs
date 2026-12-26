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
        var studentsCount = await _db.Students.CountAsync();
        var teachersCount = await _db.Teachers.CountAsync();

        return Ok(new
        {
            studentsCount,
            teachersCount,
            attendanceRate = 93 // Placeholder until attendance module is added
        });
    }
}
