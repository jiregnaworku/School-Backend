using Microsoft.EntityFrameworkCore;
using SchoolBackend.Models;

namespace SchoolBackend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();
    public DbSet<StudentIdCardMetadata> StudentIdCardMetadata => Set<StudentIdCardMetadata>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherDocument> TeacherDocuments => Set<TeacherDocument>();
    public DbSet<StudentPayment> StudentPayments => Set<StudentPayment>();
    public DbSet<AccountantLedgerEntry> AccountantLedgerEntries => Set<AccountantLedgerEntry>();
    public DbSet<PayrollSalary> PayrollSalaries => Set<PayrollSalary>();
    public DbSet<PayrollRecurringDeduction> PayrollRecurringDeductions => Set<PayrollRecurringDeduction>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<PayrollEntry> PayrollEntries => Set<PayrollEntry>();
    public DbSet<PayrollTaxBracket> PayrollTaxBrackets => Set<PayrollTaxBracket>();
    public DbSet<PayrollPensionRate> PayrollPensionRates => Set<PayrollPensionRate>();
    public DbSet<PayrollRunTaxBracketSnapshot> PayrollRunTaxBracketSnapshots => Set<PayrollRunTaxBracketSnapshot>();
    public DbSet<PayrollAuditLog> PayrollAuditLogs => Set<PayrollAuditLog>();

    public override int SaveChanges() => SaveChanges(true);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ConvertDeletesToSoftDeletes();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(true, cancellationToken);

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ConvertDeletesToSoftDeletes();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.HasQueryFilter(u => !u.IsDeleted);
            entity.HasIndex(u => u.StaffId).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");
            entity.HasKey(s => s.Id);
            entity.HasQueryFilter(s => !s.IsDeleted);
            entity.HasIndex(s => s.StudentId).IsUnique();

            entity.HasMany(s => s.Guardians)
                .WithOne(g => g.Student)
                .HasForeignKey(g => g.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(s => s.Documents)
                .WithOne(d => d.Student)
                .HasForeignKey(d => d.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Guardian>(entity =>
        {
            entity.ToTable("StudentGuardians");
            entity.HasKey(g => g.DbId);
            entity.HasQueryFilter(g => !g.IsDeleted && g.Student != null && !g.Student.IsDeleted);
        });

        modelBuilder.Entity<StudentDocument>(entity =>
        {
            entity.ToTable("StudentDocuments");
            entity.HasKey(d => d.DbId);
            entity.HasQueryFilter(d => !d.IsDeleted && d.Student != null && !d.Student.IsDeleted);
        });

        modelBuilder.Entity<StudentIdCardMetadata>(entity =>
        {
            entity.ToTable("StudentIdCardMetadata");
            entity.HasKey(metadata => metadata.StudentDbId);
            entity.HasQueryFilter(metadata =>
                !metadata.IsDeleted && metadata.Student != null && !metadata.Student.IsDeleted);
            entity.HasIndex(metadata => metadata.VerificationToken).IsUnique();
            entity.Property(metadata => metadata.VerificationToken).HasMaxLength(64).IsRequired();
            entity.HasOne(metadata => metadata.Student)
                .WithOne()
                .HasForeignKey<StudentIdCardMetadata>(metadata => metadata.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Teacher>(entity =>
        {
            entity.ToTable("Teachers");
            entity.HasKey(t => t.Id);
            entity.HasQueryFilter(t => !t.IsDeleted);
            entity.HasIndex(t => t.StaffId).IsUnique();

            entity.HasMany(t => t.Documents)
                .WithOne(d => d.Teacher)
                .HasForeignKey(d => d.TeacherDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TeacherDocument>(entity =>
        {
            entity.ToTable("TeacherDocuments");
            entity.HasKey(d => d.DbId);
            entity.HasQueryFilter(d => !d.IsDeleted && d.Teacher != null && !d.Teacher.IsDeleted);
        });

        modelBuilder.Entity<StudentPayment>(entity =>
        {
            entity.ToTable("StudentPayments");
            entity.HasKey(payment => payment.Id);
            entity.HasQueryFilter(payment =>
                !payment.IsDeleted && payment.Student != null && !payment.Student.IsDeleted);
            entity.HasIndex(payment => payment.ReceiptNumber).IsUnique();
            entity.HasIndex(payment => new { payment.StudentDbId, payment.PaidAtUtc });
            entity.Property(payment => payment.ReceiptNumber).HasMaxLength(40).IsRequired();
            entity.Property(payment => payment.Amount).HasPrecision(18, 2);
            entity.Property(payment => payment.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(payment => payment.Reference).HasMaxLength(100);
            entity.HasOne(payment => payment.Student)
                .WithMany(student => student.Payments)
                .HasForeignKey(payment => payment.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccountantLedgerEntry>(entity =>
        {
            entity.ToTable("AccountantLedgerEntries");
            entity.HasKey(entry => entry.Id);
            entity.HasQueryFilter(entry => !entry.IsDeleted);
            entity.HasIndex(entry => new { entry.Type, entry.OccurredAtUtc });
            entity.Property(entry => entry.Type).HasMaxLength(20).IsRequired();
            entity.Property(entry => entry.Category).HasMaxLength(40).IsRequired();
            entity.Property(entry => entry.Description).HasMaxLength(200).IsRequired();
            entity.Property(entry => entry.Amount).HasPrecision(18, 2);
            entity.Property(entry => entry.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(entry => entry.Reference).HasMaxLength(100);
        });

        modelBuilder.Entity<PayrollSalary>(entity =>
        {
            entity.ToTable("PayrollSalaries");
            entity.HasKey(salary => salary.Id);
            entity.HasQueryFilter(salary => !salary.IsDeleted);
            entity.HasIndex(salary => salary.StaffId).IsUnique();
            entity.Property(salary => salary.StaffId).HasMaxLength(60).IsRequired();
            entity.Property(salary => salary.MonthlySalary).HasPrecision(18, 2);
            entity.Property(salary => salary.TaxableAllowance).HasPrecision(18, 2);
            entity.Property(salary => salary.NonTaxableAllowance).HasPrecision(18, 2);
            entity.Property(salary => salary.BankName).HasMaxLength(100);
            entity.Property(salary => salary.BankAccountCiphertext).HasMaxLength(512);
            entity.Property(salary => salary.BankAccountNonce).HasMaxLength(12);
            entity.Property(salary => salary.BankAccountTag).HasMaxLength(16);
            entity.HasMany(salary => salary.RecurringDeductions)
                .WithOne(deduction => deduction.PayrollSalary)
                .HasForeignKey(deduction => deduction.PayrollSalaryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PayrollRecurringDeduction>(entity =>
        {
            entity.ToTable("PayrollRecurringDeductions");
            entity.HasKey(deduction => deduction.Id);
            entity.HasQueryFilter(deduction =>
                !deduction.IsDeleted &&
                deduction.PayrollSalary != null &&
                !deduction.PayrollSalary.IsDeleted);
            entity.HasIndex(deduction => deduction.PayrollSalaryId);
            entity.Property(deduction => deduction.Name).HasMaxLength(100).IsRequired();
            entity.Property(deduction => deduction.Amount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.ToTable("PayrollRuns");
            entity.HasKey(run => run.Id);
            entity.HasQueryFilter(run => !run.IsDeleted);
            entity.HasIndex(run => run.Period).IsUnique();
            entity.Property(run => run.Period).HasMaxLength(7).IsRequired();
            entity.Property(run => run.Status).HasMaxLength(20).IsRequired();
            entity.Property(run => run.PaidBankReference).HasMaxLength(100);
            entity.Property(run => run.ReturnComment).HasMaxLength(500);
            entity.Property(run => run.EmployeePensionRatePercent).HasPrecision(6, 3);
            entity.Property(run => run.EmployerPensionRatePercent).HasPrecision(6, 3);
            entity.HasMany(run => run.Entries)
                .WithOne(entry => entry.PayrollRun)
                .HasForeignKey(entry => entry.PayrollRunId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(run => run.TaxBracketSnapshots)
                .WithOne(snapshot => snapshot.PayrollRun)
                .HasForeignKey(snapshot => snapshot.PayrollRunId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PayrollEntry>(entity =>
        {
            entity.ToTable("PayrollEntries");
            entity.HasKey(entry => entry.Id);
            entity.HasQueryFilter(entry =>
                !entry.IsDeleted && entry.PayrollRun != null && !entry.PayrollRun.IsDeleted);
            entity.HasIndex(entry => new { entry.PayrollRunId, entry.StaffId }).IsUnique();
            entity.Property(entry => entry.StaffId).HasMaxLength(60).IsRequired();
            entity.Property(entry => entry.EmployeeName).HasMaxLength(300).IsRequired();
            entity.Property(entry => entry.Role).HasMaxLength(20).IsRequired();
            entity.Property(entry => entry.Department).HasMaxLength(100);
            entity.Property(entry => entry.EmploymentType).HasMaxLength(50);
            entity.Property(entry => entry.BaseSalary).HasPrecision(18, 2);
            entity.Property(entry => entry.OvertimeAmount).HasPrecision(18, 2);
            entity.Property(entry => entry.DeductionsAmount).HasPrecision(18, 2);
            entity.Property(entry => entry.TaxableAllowances).HasPrecision(18, 2);
            entity.Property(entry => entry.NonTaxableAllowances).HasPrecision(18, 2);
            entity.Property(entry => entry.RecurringDeductions).HasPrecision(18, 2);
            entity.Property(entry => entry.BonusAmount).HasPrecision(18, 2);
            entity.Property(entry => entry.AbsenceDeduction).HasPrecision(18, 2);
            entity.Property(entry => entry.SalaryAdvance).HasPrecision(18, 2);
            entity.Property(entry => entry.OtherDeductions).HasPrecision(18, 2);
            entity.Property(entry => entry.GrossPay).HasPrecision(18, 2);
            entity.Property(entry => entry.TaxableIncome).HasPrecision(18, 2);
            entity.Property(entry => entry.IncomeTax).HasPrecision(18, 2);
            entity.Property(entry => entry.EmployeePension).HasPrecision(18, 2);
            entity.Property(entry => entry.EmployerPension).HasPrecision(18, 2);
            entity.Property(entry => entry.NetPay).HasPrecision(18, 2);
            entity.Property(entry => entry.BankNameSnapshot).HasMaxLength(100);
            entity.Property(entry => entry.BankAccountCiphertextSnapshot).HasMaxLength(512);
            entity.Property(entry => entry.BankAccountNonceSnapshot).HasMaxLength(12);
            entity.Property(entry => entry.BankAccountTagSnapshot).HasMaxLength(16);
        });

        modelBuilder.Entity<PayrollTaxBracket>(entity =>
        {
            entity.ToTable("PayrollTaxBrackets");
            entity.HasKey(bracket => bracket.Id);
            entity.HasQueryFilter(bracket => !bracket.IsDeleted);
            entity.HasIndex(bracket => new { bracket.EffectiveAtUtc, bracket.LowerBound }).IsUnique();
            entity.Property(bracket => bracket.LowerBound).HasPrecision(18, 2);
            entity.Property(bracket => bracket.UpperBound).HasPrecision(18, 2);
            entity.Property(bracket => bracket.RatePercent).HasPrecision(6, 3);
        });

        modelBuilder.Entity<PayrollPensionRate>(entity =>
        {
            entity.ToTable("PayrollPensionRates");
            entity.HasKey(rate => rate.Id);
            entity.HasQueryFilter(rate => !rate.IsDeleted);
            entity.HasIndex(rate => rate.EffectiveAtUtc).IsUnique();
            entity.Property(rate => rate.EmployeeRatePercent).HasPrecision(6, 3);
            entity.Property(rate => rate.EmployerRatePercent).HasPrecision(6, 3);
        });

        modelBuilder.Entity<PayrollRunTaxBracketSnapshot>(entity =>
        {
            entity.ToTable("PayrollRunTaxBracketSnapshots");
            entity.HasKey(snapshot => snapshot.Id);
            entity.HasQueryFilter(snapshot =>
                !snapshot.IsDeleted &&
                snapshot.PayrollRun != null &&
                !snapshot.PayrollRun.IsDeleted);
            entity.HasIndex(snapshot => new { snapshot.PayrollRunId, snapshot.LowerBound }).IsUnique();
            entity.Property(snapshot => snapshot.LowerBound).HasPrecision(18, 2);
            entity.Property(snapshot => snapshot.UpperBound).HasPrecision(18, 2);
            entity.Property(snapshot => snapshot.RatePercent).HasPrecision(6, 3);
        });

        modelBuilder.Entity<PayrollAuditLog>(entity =>
        {
            entity.ToTable("PayrollAuditLogs");
            entity.HasKey(log => log.Id);
            entity.HasIndex(log => new { log.EntityType, log.EntityId, log.OccurredAtUtc });
            entity.Property(log => log.ActorStaffId).HasMaxLength(60);
            entity.Property(log => log.Action).HasMaxLength(80).IsRequired();
            entity.Property(log => log.EntityType).HasMaxLength(80).IsRequired();
            entity.Property(log => log.EntityId).HasMaxLength(80).IsRequired();
            entity.Property(log => log.Details).HasMaxLength(4000);
        });
    }

    private void ConvertDeletesToSoftDeletes()
    {
        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>()
                     .Where(entry => entry.State == EntityState.Deleted))
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAtUtc = DateTime.UtcNow;
        }
    }
}
