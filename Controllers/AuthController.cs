using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;

    public AuthController(AppDbContext db, TokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto)
    {
        var staffId = dto.StaffId.Trim();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.StaffId == staffId && u.IsActive);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid credentials" });
        }

        var token = _tokenService.CreateToken(user);

        return Ok(new LoginResponseDto
        {
            AccessToken = token,
            User = new UserSummaryDto
            {
                Id = user.Id,
                StaffId = user.StaffId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role
            }
        });
    }

    [HttpPost("register")]
    [Authorize(Roles = "admin,director")]
    public async Task<ActionResult<UserSummaryDto>> Register([FromBody] RegisterRequestDto dto)
    {
        var staffId = dto.StaffId.Trim();
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.StaffId == staffId))
            return Conflict(new { message = $"Staff ID '{staffId}' is already registered." });

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = $"Email '{email}' is already registered." });

        var user = new User
        {
            StaffId = staffId,
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 12),
            Role = dto.Role,
            Phone = dto.Phone?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new UserSummaryDto
        {
            Id = user.Id,
            StaffId = user.StaffId,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role
        });
    }
}
