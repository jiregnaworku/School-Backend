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
    private readonly IUserManagementService _userManagementService;

    public AuthController(
        AppDbContext db,
        TokenService tokenService,
        IUserManagementService userManagementService)
    {
        _db = db;
        _tokenService = tokenService;
        _userManagementService = userManagementService;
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
    [Authorize(Roles = "admin")]
    public async Task<ActionResult<UserSummaryDto>> Register(
        [FromBody] CreateUserRequest dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var user = await _userManagementService.CreateAsync(dto, cancellationToken);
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
        catch (UserConflictException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}
