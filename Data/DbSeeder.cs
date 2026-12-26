using Microsoft.EntityFrameworkCore;
using SchoolBackend.Models;

namespace SchoolBackend.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        await db.Database.EnsureCreatedAsync();

        var seedUsers = new[]
        {
            new
            {
                StaffId = "A001",
                FirstName = "Admin",
                LastName = "User",
                Email = "admin@yamschool.local",
                Password = "adminpass",
                Role = "admin",
                Phone = "+1234567890"
            },
            new
            {
                StaffId = "T100",
                FirstName = "Teacher",
                LastName = "User",
                Email = "teacher@yamschool.local",
                Password = "teachpass",
                Role = "teacher",
                Phone = "+1234567891"
            },
            new
            {
                StaffId = "S200",
                FirstName = "Staff",
                LastName = "User",
                Email = "staff@yamschool.local",
                Password = "staffpass",
                Role = "staff",
                Phone = "+1234567892"
            }
        };

        foreach (var seed in seedUsers)
        {
            var exists = await db.Users.AnyAsync(u => u.StaffId == seed.StaffId || u.Email == seed.Email);
            if (!exists)
            {
                db.Users.Add(new User
                {
                    StaffId = seed.StaffId,
                    FirstName = seed.FirstName,
                    LastName = seed.LastName,
                    Email = seed.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(seed.Password, workFactor: 12),
                    Role = seed.Role,
                    Phone = seed.Phone,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                logger.LogInformation("Seeded user {StaffId} ({Role})", seed.StaffId, seed.Role);
            }
        }

        await db.SaveChangesAsync();
    }
}
