using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("teachers")]
[Authorize]
public class TeachersController : ControllerBase
{
    private readonly AppDbContext _db;

    public TeachersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<TeacherResponseDto>>> GetAll()
    {
        var teachers = await _db.Teachers
            .Include(t => t.Documents)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return Ok(teachers.Select(TeacherResponseDto.FromEntity).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TeacherResponseDto>> GetById(string id)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Teacher not found" });

        var teacher = await _db.Teachers
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.Id == dbId);

        if (teacher is null)
            return NotFound(new { message = "Teacher not found" });

        return Ok(TeacherResponseDto.FromEntity(teacher));
    }

    [HttpGet("staff-id/{staffId}")]
    public async Task<ActionResult<TeacherResponseDto>> GetByStaffId(string staffId)
    {
        var teacher = await _db.Teachers
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.StaffId == staffId);

        if (teacher is null)
            return NotFound(new { message = "Teacher not found" });

        return Ok(TeacherResponseDto.FromEntity(teacher));
    }

    [HttpPost]
    [Authorize(Roles = "admin,director")]
    public async Task<ActionResult<TeacherResponseDto>> Create([FromBody] CreateTeacherDto dto)
    {
        var staffId = dto.StaffId.Trim();
        if (await _db.Teachers.IgnoreQueryFilters().AnyAsync(t => t.StaffId == staffId))
            return Conflict(new { message = $"Teacher with Staff ID '{staffId}' already exists." });

        var computedFullName = !string.IsNullOrWhiteSpace(dto.FullName)
            ? dto.FullName.Trim()
            : string.Join(" ", new[] { dto.FirstName, dto.MiddleName, dto.LastName }
                .Where(p => !string.IsNullOrWhiteSpace(p)));

        var teacher = new Teacher
        {
            StaffId = staffId,
            FirstName = dto.FirstName,
            MiddleName = dto.MiddleName,
            LastName = dto.LastName,
            FullName = computedFullName,
            Dob = dto.Dob,
            Gender = dto.Gender,
            Email = dto.Email,
            Phone = dto.Phone,
            Address = dto.Address,
            Nationality = dto.Nationality,
            Qualifications = dto.Qualifications,
            Subjects = dto.Subjects,
            HireDate = dto.HireDate,
            EmploymentType = dto.EmploymentType,
            Department = dto.Department,
            Photo = dto.Photo,
            Documents = (dto.Documents ?? new()).Select(d => new TeacherDocument
            {
                Id = d.Id,
                Name = d.Name,
                FileName = d.FileName
            }).ToList(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Teachers.Add(teacher);
        await _db.SaveChangesAsync();

        var result = TeacherResponseDto.FromEntity(teacher);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPatch("{id}")]
    [Authorize(Roles = "admin,director")]
    public async Task<ActionResult<TeacherResponseDto>> Update(string id, [FromBody] UpdateTeacherDto dto)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Teacher not found" });

        var teacher = await _db.Teachers
            .Include(t => t.Documents)
            .FirstOrDefaultAsync(t => t.Id == dbId);

        if (teacher is null)
            return NotFound(new { message = "Teacher not found" });

        if (dto.StaffId is not null && dto.StaffId.Trim() != teacher.StaffId)
        {
            var newStaffId = dto.StaffId.Trim();
            if (await _db.Teachers.IgnoreQueryFilters().AnyAsync(t => t.StaffId == newStaffId && t.Id != dbId))
                return Conflict(new { message = $"Teacher with Staff ID '{newStaffId}' already exists." });
            teacher.StaffId = newStaffId;
        }

        if (dto.FirstName is not null) teacher.FirstName = dto.FirstName;
        if (dto.MiddleName is not null) teacher.MiddleName = dto.MiddleName;
        if (dto.LastName is not null) teacher.LastName = dto.LastName;
        if (dto.FullName is not null) teacher.FullName = dto.FullName;
        if (dto.Dob is not null) teacher.Dob = dto.Dob;
        if (dto.Gender is not null) teacher.Gender = dto.Gender;
        if (dto.Email is not null) teacher.Email = dto.Email;
        if (dto.Phone is not null) teacher.Phone = dto.Phone;
        if (dto.Address is not null) teacher.Address = dto.Address;
        if (dto.Nationality is not null) teacher.Nationality = dto.Nationality;
        if (dto.Qualifications is not null) teacher.Qualifications = dto.Qualifications;
        if (dto.Subjects is not null) teacher.Subjects = dto.Subjects;
        if (dto.HireDate is not null) teacher.HireDate = dto.HireDate;
        if (dto.EmploymentType is not null) teacher.EmploymentType = dto.EmploymentType;
        if (dto.Department is not null) teacher.Department = dto.Department;
        if (dto.Photo is not null) teacher.Photo = dto.Photo;

        if (dto.Documents is not null)
        {
            foreach (var document in teacher.Documents)
            {
                document.IsDeleted = true;
                document.DeletedAtUtc = DateTime.UtcNow;
            }

            teacher.Documents.AddRange(dto.Documents.Select(d => new TeacherDocument
            {
                Id = d.Id,
                Name = d.Name,
                FileName = d.FileName
            }));
        }

        teacher.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(TeacherResponseDto.FromEntity(teacher));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin,director")]
    public async Task<IActionResult> Delete(string id)
    {
        if (!int.TryParse(id, out var dbId))
            return NotFound(new { message = "Teacher not found" });

        var teacher = await _db.Teachers.FindAsync(dbId);
        if (teacher is null)
            return NotFound(new { message = "Teacher not found" });

        _db.Teachers.Remove(teacher);
        await _db.SaveChangesAsync();

        return Ok(new { deleted = true });
    }
}
