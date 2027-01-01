using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Services;

public sealed class UserManagementService : IUserManagementService
{
    private static readonly string[] ManagedRoles =
    {
        "admin",
        "director",
        "registrar",
        "teacher",
        "accountant"
    };

    private readonly AppDbContext _db;

    public UserManagementService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AdminUserResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(user => ManagedRoles.Contains(user.Role))
            .OrderBy(user => user.Role)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Select(user => new AdminUserResponse(
                user.Id,
                user.StaffId,
                user.FirstName,
                user.LastName,
                user.Email,
                user.Role,
                user.Phone,
                user.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminUserResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                user => user.Id == id && ManagedRoles.Contains(user.Role),
                cancellationToken);

        return user is null ? null : ToResponse(user);
    }

    public async Task<AdminUserResponse> CreateAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var staffId = request.StaffId.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.IgnoreQueryFilters().AnyAsync(user => user.StaffId == staffId, cancellationToken))
            throw new UserConflictException($"Staff ID '{staffId}' is already registered.");

        if (await _db.Users.IgnoreQueryFilters().AnyAsync(user => user.Email.ToLower() == email, cancellationToken))
            throw new UserConflictException($"Email '{email}' is already registered.");

        var user = new User
        {
            StaffId = staffId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            Role = request.Role,
            Phone = NormalizePhone(request.Phone),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    public async Task<AdminUserResponse?> UpdateAsync(
        int id,
        UpdateUserRequest request,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(
            user => user.Id == id && ManagedRoles.Contains(user.Role),
            cancellationToken);
        if (user is null)
            return null;

        var staffId = request.StaffId.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.IgnoreQueryFilters().AnyAsync(
                existing => existing.Id != id && existing.StaffId == staffId,
                cancellationToken))
        {
            throw new UserConflictException($"Staff ID '{staffId}' is already registered.");
        }

        if (await _db.Users.IgnoreQueryFilters().AnyAsync(
                existing => existing.Id != id && existing.Email.ToLower() == email,
                cancellationToken))
        {
            throw new UserConflictException($"Email '{email}' is already registered.");
        }

        if (user.Id == actingUserId && (request.Role != "admin" || !request.IsActive))
            throw new UserConflictException("You cannot change your own admin role or deactivate your own account.");

        if (IsLastActiveAdminChange(user, request.Role, request.IsActive) &&
            await GetActiveAdminCountAsync(cancellationToken) == 1)
        {
            throw new UserConflictException("The last active admin account cannot be demoted or deactivated.");
        }

        user.StaffId = staffId;
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Email = email;
        user.Role = request.Role;
        user.Phone = NormalizePhone(request.Phone);
        user.IsActive = request.IsActive;
        if (!string.IsNullOrEmpty(request.NewPassword))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 12);
        user.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    public async Task<bool> DeleteAsync(
        int id,
        int actingUserId,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(
            user => user.Id == id && ManagedRoles.Contains(user.Role),
            cancellationToken);
        if (user is null)
            return false;

        if (user.Id == actingUserId)
            throw new UserConflictException("You cannot delete your own admin account.");

        if (user.Role == "admin" && user.IsActive &&
            await GetActiveAdminCountAsync(cancellationToken) == 1)
        {
            throw new UserConflictException("The last active admin account cannot be deleted.");
        }

        user.IsActive = false;
        _db.Users.Remove(user);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<int> GetActiveAdminCountAsync(CancellationToken cancellationToken) =>
        _db.Users.CountAsync(user => user.Role == "admin" && user.IsActive, cancellationToken);

    private static bool IsLastActiveAdminChange(User user, string newRole, bool isActive) =>
        user.Role == "admin" &&
        user.IsActive &&
        (newRole != "admin" || !isActive);

    private static string? NormalizePhone(string? phone) =>
        string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    private static AdminUserResponse ToResponse(User user) =>
        new(
            user.Id,
            user.StaffId,
            user.FirstName,
            user.LastName,
            user.Email,
            user.Role,
            user.Phone,
            user.IsActive);
}
