using Microsoft.EntityFrameworkCore;
using SchoolBackend.Models;

namespace SchoolBackend.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        await db.Database.EnsureCreatedAsync();
        await EnsureStudentIdCardMetadataTableAsync(db);

        // Migrate any legacy 'staff' role accounts to 'accountant'
        var legacyStaffUsers = await db.Users
            .Where(u => u.Role == "staff")
            .ToListAsync();

        foreach (var legacyUser in legacyStaffUsers)
        {
            legacyUser.Role = "accountant";
            if (legacyUser.FirstName == "Staff")
                legacyUser.FirstName = "Accountant";
            if (legacyUser.Email == "staff@yamschool.local")
            {
                var emailTaken = await db.Users.AnyAsync(u => u.Email == "accountant@yamschool.local");
                if (!emailTaken)
                    legacyUser.Email = "accountant@yamschool.local";
            }
            legacyUser.UpdatedAt = DateTime.UtcNow;
            logger.LogInformation("Migrated legacy staff user {StaffId} to role 'accountant'", legacyUser.StaffId);
        }

        if (legacyStaffUsers.Count > 0)
            await db.SaveChangesAsync();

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
                Phone = "+251912345670"
            },
            new
            {
                StaffId = "D100",
                FirstName = "Director",
                LastName = "User",
                Email = "director@yamschool.local",
                Password = "directorpass",
                Role = "director",
                Phone = "+251912345671"
            },
            new
            {
                StaffId = "R100",
                FirstName = "Registrar",
                LastName = "User",
                Email = "registrar@yamschool.local",
                Password = "registrarpass",
                Role = "registrar",
                Phone = "+251912345672"
            },
            new
            {
                StaffId = "T100",
                FirstName = "Teacher",
                LastName = "User",
                Email = "teacher@yamschool.local",
                Password = "teachpass",
                Role = "teacher",
                Phone = "+251912345673"
            },
            new
            {
                StaffId = "S200",
                FirstName = "Accountant",
                LastName = "User",
                Email = "accountant@yamschool.local",
                Password = "staffpass",
                Role = "accountant",
                Phone = "+251912345674"
            },
            new
            {
                StaffId = "ST100",
                FirstName = "Student",
                LastName = "User",
                Email = "student@yamschool.local",
                Password = "studentpass",
                Role = "student",
                Phone = "+251912345675"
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

    private static async Task EnsureStudentIdCardMetadataTableAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
            ? """
              CREATE TABLE IF NOT EXISTS `StudentIdCardMetadata` (
                  `StudentDbId` int NOT NULL,
                  `VerificationToken` varchar(64) NOT NULL,
                  `GenerationCount` int NOT NULL DEFAULT 0,
                  `ReprintCount` int NOT NULL DEFAULT 0,
                  `FirstGeneratedAtUtc` datetime NULL,
                  `LastGeneratedAtUtc` datetime NULL,
                  `LastPrintedAtUtc` datetime NULL,
                  CONSTRAINT `PK_StudentIdCardMetadata` PRIMARY KEY (`StudentDbId`),
                  CONSTRAINT `IX_StudentIdCardMetadata_VerificationToken` UNIQUE (`VerificationToken`),
                  CONSTRAINT `FK_StudentIdCardMetadata_Students_StudentDbId`
                      FOREIGN KEY (`StudentDbId`) REFERENCES `Students` (`Id`) ON DELETE CASCADE
              ) ENGINE=InnoDB;
              """
            : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                ? """
                  CREATE TABLE IF NOT EXISTS "StudentIdCardMetadata" (
                      "StudentDbId" INTEGER NOT NULL PRIMARY KEY,
                      "VerificationToken" TEXT NOT NULL,
                      "GenerationCount" INTEGER NOT NULL DEFAULT 0,
                      "ReprintCount" INTEGER NOT NULL DEFAULT 0,
                      "FirstGeneratedAtUtc" TEXT NULL,
                      "LastGeneratedAtUtc" TEXT NULL,
                      "LastPrintedAtUtc" TEXT NULL,
                      CONSTRAINT "FK_StudentIdCardMetadata_Students_StudentDbId"
                          FOREIGN KEY ("StudentDbId") REFERENCES "Students" ("Id") ON DELETE CASCADE,
                      CONSTRAINT "IX_StudentIdCardMetadata_VerificationToken" UNIQUE ("VerificationToken")
                  );
                  """
                : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                    ? """
                      IF OBJECT_ID(N'[StudentIdCardMetadata]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [StudentIdCardMetadata] (
                              [StudentDbId] int NOT NULL,
                              [VerificationToken] nvarchar(64) NOT NULL,
                              [GenerationCount] int NOT NULL CONSTRAINT [DF_StudentIdCardMetadata_GenerationCount] DEFAULT 0,
                              [ReprintCount] int NOT NULL CONSTRAINT [DF_StudentIdCardMetadata_ReprintCount] DEFAULT 0,
                              [FirstGeneratedAtUtc] datetime2 NULL,
                              [LastGeneratedAtUtc] datetime2 NULL,
                              [LastPrintedAtUtc] datetime2 NULL,
                              CONSTRAINT [PK_StudentIdCardMetadata] PRIMARY KEY ([StudentDbId]),
                              CONSTRAINT [FK_StudentIdCardMetadata_Students_StudentDbId]
                                  FOREIGN KEY ([StudentDbId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
                          );
                          CREATE UNIQUE INDEX [IX_StudentIdCardMetadata_VerificationToken]
                              ON [StudentIdCardMetadata] ([VerificationToken]);
                      END;
                      """
                    : throw new NotSupportedException($"Unsupported database provider '{provider}'.");

        await db.Database.ExecuteSqlRawAsync(sql);
    }
}
