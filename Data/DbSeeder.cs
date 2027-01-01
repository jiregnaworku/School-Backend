using Microsoft.EntityFrameworkCore;
using System.Data;
using SchoolBackend.Models;

namespace SchoolBackend.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        await db.Database.EnsureCreatedAsync();
        await EnsureStudentIdCardMetadataTableAsync(db);
        await EnsureStudentPaymentsTableAsync(db);
        await EnsureAccountantLedgerTableAsync(db);
        await EnsurePayrollTablesAsync(db);
        await EnsurePayrollAdditiveColumnsAsync(db);
        await EnsurePayrollSupportingTablesAsync(db);
        await EnsureSoftDeleteColumnsAsync(db);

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

    private static async Task EnsureStudentPaymentsTableAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
            ? """
              CREATE TABLE IF NOT EXISTS `StudentPayments` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `StudentDbId` int NOT NULL,
                  `ReceiptNumber` varchar(40) NOT NULL,
                  `Amount` decimal(18,2) NOT NULL,
                  `MonthsCovered` int NOT NULL,
                  `PaymentMethod` varchar(30) NOT NULL,
                  `Reference` varchar(100) NULL,
                  `PaidAtUtc` datetime NOT NULL,
                  `RecordedAtUtc` datetime NOT NULL,
                  CONSTRAINT `PK_StudentPayments` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_StudentPayments_ReceiptNumber` UNIQUE (`ReceiptNumber`),
                  INDEX `IX_StudentPayments_StudentDbId_PaidAtUtc` (`StudentDbId`, `PaidAtUtc`),
                  CONSTRAINT `FK_StudentPayments_Students_StudentDbId`
                      FOREIGN KEY (`StudentDbId`) REFERENCES `Students` (`Id`) ON DELETE CASCADE
              ) ENGINE=InnoDB;
              """
            : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                ? """
                  CREATE TABLE IF NOT EXISTS "StudentPayments" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "StudentDbId" INTEGER NOT NULL,
                      "ReceiptNumber" TEXT NOT NULL,
                      "Amount" TEXT NOT NULL,
                      "MonthsCovered" INTEGER NOT NULL,
                      "PaymentMethod" TEXT NOT NULL,
                      "Reference" TEXT NULL,
                      "PaidAtUtc" TEXT NOT NULL,
                      "RecordedAtUtc" TEXT NOT NULL,
                      CONSTRAINT "IX_StudentPayments_ReceiptNumber" UNIQUE ("ReceiptNumber"),
                      CONSTRAINT "FK_StudentPayments_Students_StudentDbId"
                          FOREIGN KEY ("StudentDbId") REFERENCES "Students" ("Id") ON DELETE CASCADE
                  );
                  CREATE INDEX IF NOT EXISTS "IX_StudentPayments_StudentDbId_PaidAtUtc"
                      ON "StudentPayments" ("StudentDbId", "PaidAtUtc");
                  """
                : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                    ? """
                      IF OBJECT_ID(N'[StudentPayments]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [StudentPayments] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [StudentDbId] int NOT NULL,
                              [ReceiptNumber] nvarchar(40) NOT NULL,
                              [Amount] decimal(18,2) NOT NULL,
                              [MonthsCovered] int NOT NULL,
                              [PaymentMethod] nvarchar(30) NOT NULL,
                              [Reference] nvarchar(100) NULL,
                              [PaidAtUtc] datetimeoffset NOT NULL,
                              [RecordedAtUtc] datetimeoffset NOT NULL,
                              CONSTRAINT [PK_StudentPayments] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_StudentPayments_ReceiptNumber] UNIQUE ([ReceiptNumber]),
                              CONSTRAINT [FK_StudentPayments_Students_StudentDbId]
                                  FOREIGN KEY ([StudentDbId]) REFERENCES [Students] ([Id]) ON DELETE CASCADE
                          );
                          CREATE INDEX [IX_StudentPayments_StudentDbId_PaidAtUtc]
                              ON [StudentPayments] ([StudentDbId], [PaidAtUtc]);
                      END;
                      """
                    : throw new NotSupportedException($"Unsupported database provider '{provider}'.");

        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureSoftDeleteColumnsAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var tables = new[]
        {
            "Users",
            "Students",
            "StudentGuardians",
            "StudentDocuments",
            "StudentIdCardMetadata",
            "Teachers",
            "TeacherDocuments",
            "StudentPayments",
            "AccountantLedgerEntries",
            "PayrollSalaries",
            "PayrollRuns",
            "PayrollEntries",
            "PayrollRecurringDeductions",
            "PayrollTaxBrackets",
            "PayrollPensionRates",
            "PayrollRunTaxBracketSnapshots"
        };
        var connection = db.Database.GetDbConnection();
        var shouldCloseConnection = connection.State != ConnectionState.Open;
        if (shouldCloseConnection)
            await db.Database.OpenConnectionAsync();

        try
        {
            foreach (var table in tables)
            {
                foreach (var column in new[] { "IsDeleted", "DeletedAtUtc" })
                {
                    if (await SoftDeleteColumnExistsAsync(connection, provider, table, column))
                        continue;

                    var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
                        ? column == "IsDeleted"
                            ? $"ALTER TABLE `{table}` ADD COLUMN `{column}` tinyint(1) NOT NULL DEFAULT 0;"
                            : $"ALTER TABLE `{table}` ADD COLUMN `{column}` datetime NULL;"
                        : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                            ? column == "IsDeleted"
                                ? $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" INTEGER NOT NULL DEFAULT 0;"
                                : $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" TEXT NULL;"
                            : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                                ? column == "IsDeleted"
                                    ? $"ALTER TABLE [{table}] ADD [{column}] bit NOT NULL CONSTRAINT [DF_{table}_{column}] DEFAULT 0;"
                                    : $"ALTER TABLE [{table}] ADD [{column}] datetime2 NULL;"
                                : throw new NotSupportedException($"Unsupported database provider '{provider}'.");

                    await db.Database.ExecuteSqlRawAsync(sql);
                }
            }
        }
        finally
        {
            if (shouldCloseConnection)
                await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task<bool> SoftDeleteColumnExistsAsync(
        System.Data.Common.DbConnection connection,
        string provider,
        string table,
        string column)
    {
        await using var command = connection.CreateCommand();
        if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            command.CommandText = $"PRAGMA table_info(\"{table}\");";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (reader.GetString(1).Equals(column, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        command.CommandText = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
            ? "SELECT COUNT(*) FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @table AND column_name = @column;"
            : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                ? "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @table AND COLUMN_NAME = @column;"
                : throw new NotSupportedException($"Unsupported database provider '{provider}'.");
        var tableParameter = command.CreateParameter();
        tableParameter.ParameterName = "@table";
        tableParameter.Value = table;
        command.Parameters.Add(tableParameter);
        var columnParameter = command.CreateParameter();
        columnParameter.ParameterName = "@column";
        columnParameter.Value = column;
        command.Parameters.Add(columnParameter);

        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count > 0;
    }

    private static async Task EnsurePayrollTablesAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
            ? """
              CREATE TABLE IF NOT EXISTS `PayrollSalaries` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `StaffId` varchar(60) NOT NULL,
                  `MonthlySalary` decimal(18,2) NOT NULL,
                  `UpdatedAtUtc` datetime NOT NULL,
                  CONSTRAINT `PK_PayrollSalaries` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_PayrollSalaries_StaffId` UNIQUE (`StaffId`)
              ) ENGINE=InnoDB;
              CREATE TABLE IF NOT EXISTS `PayrollRuns` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `Period` varchar(7) NOT NULL,
                  `Status` varchar(20) NOT NULL,
                  `CreatedAtUtc` datetime NOT NULL,
                  `PaidAtUtc` datetime NULL,
                  CONSTRAINT `PK_PayrollRuns` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_PayrollRuns_Period` UNIQUE (`Period`)
              ) ENGINE=InnoDB;
              CREATE TABLE IF NOT EXISTS `PayrollEntries` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `PayrollRunId` int NOT NULL,
                  `StaffId` varchar(60) NOT NULL,
                  `EmployeeName` varchar(300) NOT NULL,
                  `Role` varchar(20) NOT NULL,
                  `Department` varchar(100) NULL,
                  `EmploymentType` varchar(50) NULL,
                  `BaseSalary` decimal(18,2) NOT NULL,
                  `OvertimeAmount` decimal(18,2) NOT NULL,
                  `DeductionsAmount` decimal(18,2) NOT NULL,
                  CONSTRAINT `PK_PayrollEntries` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_PayrollEntries_PayrollRunId_StaffId` UNIQUE (`PayrollRunId`, `StaffId`),
                  CONSTRAINT `FK_PayrollEntries_PayrollRuns_PayrollRunId`
                      FOREIGN KEY (`PayrollRunId`) REFERENCES `PayrollRuns` (`Id`) ON DELETE RESTRICT
              ) ENGINE=InnoDB;
              """
            : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                ? """
                  CREATE TABLE IF NOT EXISTS "PayrollSalaries" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "StaffId" TEXT NOT NULL,
                      "MonthlySalary" TEXT NOT NULL,
                      "UpdatedAtUtc" TEXT NOT NULL,
                      CONSTRAINT "IX_PayrollSalaries_StaffId" UNIQUE ("StaffId")
                  );
                  CREATE TABLE IF NOT EXISTS "PayrollRuns" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "Period" TEXT NOT NULL,
                      "Status" TEXT NOT NULL,
                      "CreatedAtUtc" TEXT NOT NULL,
                      "PaidAtUtc" TEXT NULL,
                      CONSTRAINT "IX_PayrollRuns_Period" UNIQUE ("Period")
                  );
                  CREATE TABLE IF NOT EXISTS "PayrollEntries" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "PayrollRunId" INTEGER NOT NULL,
                      "StaffId" TEXT NOT NULL,
                      "EmployeeName" TEXT NOT NULL,
                      "Role" TEXT NOT NULL,
                      "Department" TEXT NULL,
                      "EmploymentType" TEXT NULL,
                      "BaseSalary" TEXT NOT NULL,
                      "OvertimeAmount" TEXT NOT NULL,
                      "DeductionsAmount" TEXT NOT NULL,
                      CONSTRAINT "IX_PayrollEntries_PayrollRunId_StaffId" UNIQUE ("PayrollRunId", "StaffId"),
                      CONSTRAINT "FK_PayrollEntries_PayrollRuns_PayrollRunId"
                          FOREIGN KEY ("PayrollRunId") REFERENCES "PayrollRuns" ("Id") ON DELETE RESTRICT
                  );
                  """
                : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                    ? """
                      IF OBJECT_ID(N'[PayrollSalaries]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollSalaries] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [StaffId] nvarchar(60) NOT NULL,
                              [MonthlySalary] decimal(18,2) NOT NULL,
                              [UpdatedAtUtc] datetimeoffset NOT NULL,
                              CONSTRAINT [PK_PayrollSalaries] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_PayrollSalaries_StaffId] UNIQUE ([StaffId])
                          );
                      END;
                      IF OBJECT_ID(N'[PayrollRuns]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollRuns] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [Period] nvarchar(7) NOT NULL,
                              [Status] nvarchar(20) NOT NULL,
                              [CreatedAtUtc] datetimeoffset NOT NULL,
                              [PaidAtUtc] datetimeoffset NULL,
                              CONSTRAINT [PK_PayrollRuns] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_PayrollRuns_Period] UNIQUE ([Period])
                          );
                      END;
                      IF OBJECT_ID(N'[PayrollEntries]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollEntries] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [PayrollRunId] int NOT NULL,
                              [StaffId] nvarchar(60) NOT NULL,
                              [EmployeeName] nvarchar(300) NOT NULL,
                              [Role] nvarchar(20) NOT NULL,
                              [Department] nvarchar(100) NULL,
                              [EmploymentType] nvarchar(50) NULL,
                              [BaseSalary] decimal(18,2) NOT NULL,
                              [OvertimeAmount] decimal(18,2) NOT NULL,
                              [DeductionsAmount] decimal(18,2) NOT NULL,
                              CONSTRAINT [PK_PayrollEntries] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_PayrollEntries_PayrollRunId_StaffId] UNIQUE ([PayrollRunId], [StaffId]),
                              CONSTRAINT [FK_PayrollEntries_PayrollRuns_PayrollRunId]
                                  FOREIGN KEY ([PayrollRunId]) REFERENCES [PayrollRuns] ([Id]) ON DELETE NO ACTION
                          );
                      END;
                      """
                    : throw new NotSupportedException($"Unsupported database provider '{provider}'.");

        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsurePayrollAdditiveColumnsAsync(AppDbContext db)
    {
        await EnsureColumnAsync(db, "Teachers", "IsActive",
            "tinyint(1) NOT NULL DEFAULT 1", "INTEGER NOT NULL DEFAULT 1",
            "bit NOT NULL CONSTRAINT [DF_Teachers_IsActive] DEFAULT 1");
        await EnsureColumnAsync(db, "PayrollSalaries", "TaxableAllowance",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "NonTaxableAllowance",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "RecurringDeductionsRecorded",
            "tinyint(1) NULL", "INTEGER NULL", "bit NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "IsPensionEligible",
            "tinyint(1) NULL", "INTEGER NULL", "bit NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "IsActive",
            "tinyint(1) NOT NULL DEFAULT 1", "INTEGER NOT NULL DEFAULT 1",
            "bit NOT NULL CONSTRAINT [DF_PayrollSalaries_IsActive] DEFAULT 1");
        await EnsureColumnAsync(db, "PayrollSalaries", "BankName",
            "varchar(100) NULL", "TEXT NULL", "nvarchar(100) NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "BankAccountCiphertext",
            "longblob NULL", "BLOB NULL", "varbinary(512) NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "BankAccountNonce",
            "varbinary(12) NULL", "BLOB NULL", "varbinary(12) NULL");
        await EnsureColumnAsync(db, "PayrollSalaries", "BankAccountTag",
            "varbinary(16) NULL", "BLOB NULL", "varbinary(16) NULL");

        await EnsureColumnAsync(db, "PayrollRuns", "PaidBankReference",
            "varchar(100) NULL", "TEXT NULL", "nvarchar(100) NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "ApprovedAtUtc",
            "datetime NULL", "TEXT NULL", "datetimeoffset NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "ApprovedByUserId",
            "int NULL", "INTEGER NULL", "int NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "ReturnedAtUtc",
            "datetime NULL", "TEXT NULL", "datetimeoffset NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "ReturnedByUserId",
            "int NULL", "INTEGER NULL", "int NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "ReturnComment",
            "varchar(500) NULL", "TEXT NULL", "nvarchar(500) NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "CreatedByUserId",
            "int NULL", "INTEGER NULL", "int NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "TaxSettingsEffectiveAtUtc",
            "datetime NULL", "TEXT NULL", "datetimeoffset NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "PensionSettingsEffectiveAtUtc",
            "datetime NULL", "TEXT NULL", "datetimeoffset NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "EmployeePensionRatePercent",
            "decimal(6,3) NULL", "TEXT NULL", "decimal(6,3) NULL");
        await EnsureColumnAsync(db, "PayrollRuns", "EmployerPensionRatePercent",
            "decimal(6,3) NULL", "TEXT NULL", "decimal(6,3) NULL");

        await EnsureColumnAsync(db, "PayrollEntries", "TaxableAllowances",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "NonTaxableAllowances",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "RecurringDeductions",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "BonusAmount",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "AbsenceDeduction",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "SalaryAdvance",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "OtherDeductions",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "GrossPay",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "TaxableIncome",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "IncomeTax",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "EmployeePension",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "EmployerPension",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "NetPay",
            "decimal(18,2) NULL", "TEXT NULL", "decimal(18,2) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "IsPensionEligible",
            "tinyint(1) NULL", "INTEGER NULL", "bit NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "BankNameSnapshot",
            "varchar(100) NULL", "TEXT NULL", "nvarchar(100) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "BankAccountCiphertextSnapshot",
            "varbinary(512) NULL", "BLOB NULL", "varbinary(512) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "BankAccountNonceSnapshot",
            "varbinary(12) NULL", "BLOB NULL", "varbinary(12) NULL");
        await EnsureColumnAsync(db, "PayrollEntries", "BankAccountTagSnapshot",
            "varbinary(16) NULL", "BLOB NULL", "varbinary(16) NULL");
    }

    private static async Task EnsureColumnAsync(
        AppDbContext db,
        string table,
        string column,
        string mysqlDefinition,
        string sqliteDefinition,
        string sqlServerDefinition)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var connection = db.Database.GetDbConnection();
        var shouldCloseConnection = connection.State != ConnectionState.Open;
        if (shouldCloseConnection)
            await db.Database.OpenConnectionAsync();

        try
        {
            if (await SoftDeleteColumnExistsAsync(connection, provider, table, column))
                return;

            var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
                ? $"ALTER TABLE `{table}` ADD COLUMN `{column}` {mysqlDefinition};"
                : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                    ? $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {sqliteDefinition};"
                    : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                        ? $"ALTER TABLE [{table}] ADD [{column}] {sqlServerDefinition};"
                        : throw new NotSupportedException($"Unsupported database provider '{provider}'.");
            await db.Database.ExecuteSqlRawAsync(sql);
        }
        finally
        {
            if (shouldCloseConnection)
                await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task EnsurePayrollSupportingTablesAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
            ? """
              CREATE TABLE IF NOT EXISTS `PayrollRecurringDeductions` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `PayrollSalaryId` int NOT NULL,
                  `Name` varchar(100) NOT NULL,
                  `Amount` decimal(18,2) NOT NULL,
                  `IsDeleted` tinyint(1) NOT NULL DEFAULT 0,
                  `DeletedAtUtc` datetime NULL,
                  CONSTRAINT `PK_PayrollRecurringDeductions` PRIMARY KEY (`Id`),
                  INDEX `IX_PayrollRecurringDeductions_PayrollSalaryId` (`PayrollSalaryId`),
                  CONSTRAINT `FK_PayrollRecurringDeductions_PayrollSalaries_PayrollSalaryId`
                      FOREIGN KEY (`PayrollSalaryId`) REFERENCES `PayrollSalaries` (`Id`) ON DELETE RESTRICT
              ) ENGINE=InnoDB;
              CREATE TABLE IF NOT EXISTS `PayrollTaxBrackets` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `EffectiveAtUtc` datetime NOT NULL,
                  `LowerBound` decimal(18,2) NOT NULL,
                  `UpperBound` decimal(18,2) NULL,
                  `RatePercent` decimal(6,3) NOT NULL,
                  `IsDeleted` tinyint(1) NOT NULL DEFAULT 0,
                  `DeletedAtUtc` datetime NULL,
                  CONSTRAINT `PK_PayrollTaxBrackets` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_PayrollTaxBrackets_EffectiveAtUtc_LowerBound`
                      UNIQUE (`EffectiveAtUtc`, `LowerBound`)
              ) ENGINE=InnoDB;
              CREATE TABLE IF NOT EXISTS `PayrollPensionRates` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `EffectiveAtUtc` datetime NOT NULL,
                  `EmployeeRatePercent` decimal(6,3) NOT NULL,
                  `EmployerRatePercent` decimal(6,3) NOT NULL,
                  `IsDeleted` tinyint(1) NOT NULL DEFAULT 0,
                  `DeletedAtUtc` datetime NULL,
                  CONSTRAINT `PK_PayrollPensionRates` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_PayrollPensionRates_EffectiveAtUtc` UNIQUE (`EffectiveAtUtc`)
              ) ENGINE=InnoDB;
              CREATE TABLE IF NOT EXISTS `PayrollRunTaxBracketSnapshots` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `PayrollRunId` int NOT NULL,
                  `EffectiveAtUtc` datetime NOT NULL,
                  `LowerBound` decimal(18,2) NOT NULL,
                  `UpperBound` decimal(18,2) NULL,
                  `RatePercent` decimal(6,3) NOT NULL,
                  `IsDeleted` tinyint(1) NOT NULL DEFAULT 0,
                  `DeletedAtUtc` datetime NULL,
                  CONSTRAINT `PK_PayrollRunTaxBracketSnapshots` PRIMARY KEY (`Id`),
                  CONSTRAINT `IX_PayrollRunTaxBracketSnapshots_RunId_LowerBound`
                      UNIQUE (`PayrollRunId`, `LowerBound`),
                  CONSTRAINT `FK_PayrollRunTaxBracketSnapshots_PayrollRuns_PayrollRunId`
                      FOREIGN KEY (`PayrollRunId`) REFERENCES `PayrollRuns` (`Id`) ON DELETE RESTRICT
              ) ENGINE=InnoDB;
              CREATE TABLE IF NOT EXISTS `PayrollAuditLogs` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `ActorUserId` int NULL,
                  `ActorStaffId` varchar(60) NULL,
                  `Action` varchar(80) NOT NULL,
                  `EntityType` varchar(80) NOT NULL,
                  `EntityId` varchar(80) NOT NULL,
                  `OccurredAtUtc` datetime NOT NULL,
                  `Details` text NULL,
                  CONSTRAINT `PK_PayrollAuditLogs` PRIMARY KEY (`Id`),
                  INDEX `IX_PayrollAuditLogs_EntityType_EntityId_OccurredAtUtc`
                      (`EntityType`, `EntityId`, `OccurredAtUtc`)
              ) ENGINE=InnoDB;
              """
            : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                ? """
                  CREATE TABLE IF NOT EXISTS "PayrollRecurringDeductions" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "PayrollSalaryId" INTEGER NOT NULL,
                      "Name" TEXT NOT NULL,
                      "Amount" TEXT NOT NULL,
                      "IsDeleted" INTEGER NOT NULL DEFAULT 0,
                      "DeletedAtUtc" TEXT NULL,
                      CONSTRAINT "FK_PayrollRecurringDeductions_PayrollSalaries_PayrollSalaryId"
                          FOREIGN KEY ("PayrollSalaryId") REFERENCES "PayrollSalaries" ("Id") ON DELETE RESTRICT
                  );
                  CREATE INDEX IF NOT EXISTS "IX_PayrollRecurringDeductions_PayrollSalaryId"
                      ON "PayrollRecurringDeductions" ("PayrollSalaryId");
                  CREATE TABLE IF NOT EXISTS "PayrollTaxBrackets" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "EffectiveAtUtc" TEXT NOT NULL,
                      "LowerBound" TEXT NOT NULL,
                      "UpperBound" TEXT NULL,
                      "RatePercent" TEXT NOT NULL,
                      "IsDeleted" INTEGER NOT NULL DEFAULT 0,
                      "DeletedAtUtc" TEXT NULL,
                      CONSTRAINT "IX_PayrollTaxBrackets_EffectiveAtUtc_LowerBound" UNIQUE ("EffectiveAtUtc", "LowerBound")
                  );
                  CREATE TABLE IF NOT EXISTS "PayrollPensionRates" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "EffectiveAtUtc" TEXT NOT NULL,
                      "EmployeeRatePercent" TEXT NOT NULL,
                      "EmployerRatePercent" TEXT NOT NULL,
                      "IsDeleted" INTEGER NOT NULL DEFAULT 0,
                      "DeletedAtUtc" TEXT NULL,
                      CONSTRAINT "IX_PayrollPensionRates_EffectiveAtUtc" UNIQUE ("EffectiveAtUtc")
                  );
                  CREATE TABLE IF NOT EXISTS "PayrollRunTaxBracketSnapshots" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "PayrollRunId" INTEGER NOT NULL,
                      "EffectiveAtUtc" TEXT NOT NULL,
                      "LowerBound" TEXT NOT NULL,
                      "UpperBound" TEXT NULL,
                      "RatePercent" TEXT NOT NULL,
                      "IsDeleted" INTEGER NOT NULL DEFAULT 0,
                      "DeletedAtUtc" TEXT NULL,
                      CONSTRAINT "IX_PayrollRunTaxBracketSnapshots_RunId_LowerBound" UNIQUE ("PayrollRunId", "LowerBound"),
                      CONSTRAINT "FK_PayrollRunTaxBracketSnapshots_PayrollRuns_PayrollRunId"
                          FOREIGN KEY ("PayrollRunId") REFERENCES "PayrollRuns" ("Id") ON DELETE RESTRICT
                  );
                  CREATE TABLE IF NOT EXISTS "PayrollAuditLogs" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "ActorUserId" INTEGER NULL,
                      "ActorStaffId" TEXT NULL,
                      "Action" TEXT NOT NULL,
                      "EntityType" TEXT NOT NULL,
                      "EntityId" TEXT NOT NULL,
                      "OccurredAtUtc" TEXT NOT NULL,
                      "Details" TEXT NULL
                  );
                  CREATE INDEX IF NOT EXISTS "IX_PayrollAuditLogs_EntityType_EntityId_OccurredAtUtc"
                      ON "PayrollAuditLogs" ("EntityType", "EntityId", "OccurredAtUtc");
                  """
                : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                    ? """
                      IF OBJECT_ID(N'[PayrollRecurringDeductions]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollRecurringDeductions] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [PayrollSalaryId] int NOT NULL,
                              [Name] nvarchar(100) NOT NULL,
                              [Amount] decimal(18,2) NOT NULL,
                              [IsDeleted] bit NOT NULL CONSTRAINT [DF_PayrollRecurringDeductions_IsDeleted] DEFAULT 0,
                              [DeletedAtUtc] datetime2 NULL,
                              CONSTRAINT [PK_PayrollRecurringDeductions] PRIMARY KEY ([Id]),
                              CONSTRAINT [FK_PayrollRecurringDeductions_PayrollSalaries_PayrollSalaryId]
                                  FOREIGN KEY ([PayrollSalaryId]) REFERENCES [PayrollSalaries] ([Id]) ON DELETE NO ACTION
                          );
                          CREATE INDEX [IX_PayrollRecurringDeductions_PayrollSalaryId]
                              ON [PayrollRecurringDeductions] ([PayrollSalaryId]);
                      END;
                      IF OBJECT_ID(N'[PayrollTaxBrackets]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollTaxBrackets] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [EffectiveAtUtc] datetimeoffset NOT NULL,
                              [LowerBound] decimal(18,2) NOT NULL,
                              [UpperBound] decimal(18,2) NULL,
                              [RatePercent] decimal(6,3) NOT NULL,
                              [IsDeleted] bit NOT NULL CONSTRAINT [DF_PayrollTaxBrackets_IsDeleted] DEFAULT 0,
                              [DeletedAtUtc] datetime2 NULL,
                              CONSTRAINT [PK_PayrollTaxBrackets] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_PayrollTaxBrackets_EffectiveAtUtc_LowerBound]
                                  UNIQUE ([EffectiveAtUtc], [LowerBound])
                          );
                      END;
                      IF OBJECT_ID(N'[PayrollPensionRates]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollPensionRates] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [EffectiveAtUtc] datetimeoffset NOT NULL,
                              [EmployeeRatePercent] decimal(6,3) NOT NULL,
                              [EmployerRatePercent] decimal(6,3) NOT NULL,
                              [IsDeleted] bit NOT NULL CONSTRAINT [DF_PayrollPensionRates_IsDeleted] DEFAULT 0,
                              [DeletedAtUtc] datetime2 NULL,
                              CONSTRAINT [PK_PayrollPensionRates] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_PayrollPensionRates_EffectiveAtUtc] UNIQUE ([EffectiveAtUtc])
                          );
                      END;
                      IF OBJECT_ID(N'[PayrollRunTaxBracketSnapshots]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollRunTaxBracketSnapshots] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [PayrollRunId] int NOT NULL,
                              [EffectiveAtUtc] datetimeoffset NOT NULL,
                              [LowerBound] decimal(18,2) NOT NULL,
                              [UpperBound] decimal(18,2) NULL,
                              [RatePercent] decimal(6,3) NOT NULL,
                              [IsDeleted] bit NOT NULL CONSTRAINT [DF_PayrollRunTaxBracketSnapshots_IsDeleted] DEFAULT 0,
                              [DeletedAtUtc] datetime2 NULL,
                              CONSTRAINT [PK_PayrollRunTaxBracketSnapshots] PRIMARY KEY ([Id]),
                              CONSTRAINT [IX_PayrollRunTaxBracketSnapshots_RunId_LowerBound]
                                  UNIQUE ([PayrollRunId], [LowerBound]),
                              CONSTRAINT [FK_PayrollRunTaxBracketSnapshots_PayrollRuns_PayrollRunId]
                                  FOREIGN KEY ([PayrollRunId]) REFERENCES [PayrollRuns] ([Id]) ON DELETE NO ACTION
                          );
                      END;
                      IF OBJECT_ID(N'[PayrollAuditLogs]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [PayrollAuditLogs] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [ActorUserId] int NULL,
                              [ActorStaffId] nvarchar(60) NULL,
                              [Action] nvarchar(80) NOT NULL,
                              [EntityType] nvarchar(80) NOT NULL,
                              [EntityId] nvarchar(80) NOT NULL,
                              [OccurredAtUtc] datetimeoffset NOT NULL,
                              [Details] nvarchar(4000) NULL,
                              CONSTRAINT [PK_PayrollAuditLogs] PRIMARY KEY ([Id])
                          );
                          CREATE INDEX [IX_PayrollAuditLogs_EntityType_EntityId_OccurredAtUtc]
                              ON [PayrollAuditLogs] ([EntityType], [EntityId], [OccurredAtUtc]);
                      END;
                      """
                    : throw new NotSupportedException($"Unsupported database provider '{provider}'.");

        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task EnsureAccountantLedgerTableAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        var sql = provider.Contains("MySql", StringComparison.OrdinalIgnoreCase)
            ? """
              CREATE TABLE IF NOT EXISTS `AccountantLedgerEntries` (
                  `Id` int NOT NULL AUTO_INCREMENT,
                  `Type` varchar(20) NOT NULL,
                  `Category` varchar(40) NOT NULL,
                  `Description` varchar(200) NOT NULL,
                  `Amount` decimal(18,2) NOT NULL,
                  `PaymentMethod` varchar(30) NOT NULL,
                  `Reference` varchar(100) NULL,
                  `OccurredAtUtc` datetime NOT NULL,
                  `IsDeleted` tinyint(1) NOT NULL DEFAULT 0,
                  `DeletedAtUtc` datetime NULL,
                  CONSTRAINT `PK_AccountantLedgerEntries` PRIMARY KEY (`Id`),
                  INDEX `IX_AccountantLedgerEntries_Type_OccurredAtUtc` (`Type`, `OccurredAtUtc`)
              ) ENGINE=InnoDB;
              """
            : provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
                ? """
                  CREATE TABLE IF NOT EXISTS "AccountantLedgerEntries" (
                      "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                      "Type" TEXT NOT NULL,
                      "Category" TEXT NOT NULL,
                      "Description" TEXT NOT NULL,
                      "Amount" TEXT NOT NULL,
                      "PaymentMethod" TEXT NOT NULL,
                      "Reference" TEXT NULL,
                      "OccurredAtUtc" TEXT NOT NULL,
                      "IsDeleted" INTEGER NOT NULL DEFAULT 0,
                      "DeletedAtUtc" TEXT NULL
                  );
                  CREATE INDEX IF NOT EXISTS "IX_AccountantLedgerEntries_Type_OccurredAtUtc"
                      ON "AccountantLedgerEntries" ("Type", "OccurredAtUtc");
                  """
                : provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase)
                    ? """
                      IF OBJECT_ID(N'[AccountantLedgerEntries]', N'U') IS NULL
                      BEGIN
                          CREATE TABLE [AccountantLedgerEntries] (
                              [Id] int IDENTITY(1,1) NOT NULL,
                              [Type] nvarchar(20) NOT NULL,
                              [Category] nvarchar(40) NOT NULL,
                              [Description] nvarchar(200) NOT NULL,
                              [Amount] decimal(18,2) NOT NULL,
                              [PaymentMethod] nvarchar(30) NOT NULL,
                              [Reference] nvarchar(100) NULL,
                              [OccurredAtUtc] datetimeoffset NOT NULL,
                              [IsDeleted] bit NOT NULL CONSTRAINT [DF_AccountantLedgerEntries_IsDeleted] DEFAULT 0,
                              [DeletedAtUtc] datetime2 NULL,
                              CONSTRAINT [PK_AccountantLedgerEntries] PRIMARY KEY ([Id])
                          );
                          CREATE INDEX [IX_AccountantLedgerEntries_Type_OccurredAtUtc]
                              ON [AccountantLedgerEntries] ([Type], [OccurredAtUtc]);
                      END;
                      """
                    : throw new NotSupportedException($"Unsupported database provider '{provider}'.");

        await db.Database.ExecuteSqlRawAsync(sql);
    }
}
