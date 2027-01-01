using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public sealed class PayrollRun : ISoftDeletable
{
    public int Id { get; set; }

    [Required]
    [MaxLength(7)]
    public string Period { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Draft";

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? PaidAtUtc { get; set; }

    [MaxLength(100)]
    public string? PaidBankReference { get; set; }

    public DateTimeOffset? ApprovedAtUtc { get; set; }

    public int? ApprovedByUserId { get; set; }

    public DateTimeOffset? ReturnedAtUtc { get; set; }

    public int? ReturnedByUserId { get; set; }

    [MaxLength(500)]
    public string? ReturnComment { get; set; }

    public int? CreatedByUserId { get; set; }

    public DateTimeOffset? TaxSettingsEffectiveAtUtc { get; set; }

    public DateTimeOffset? PensionSettingsEffectiveAtUtc { get; set; }

    public decimal? EmployeePensionRatePercent { get; set; }

    public decimal? EmployerPensionRatePercent { get; set; }

    public List<PayrollEntry> Entries { get; set; } = new();

    public List<PayrollRunTaxBracketSnapshot> TaxBracketSnapshots { get; set; } = new();

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}

public sealed class PayrollEntry : ISoftDeletable
{
    public int Id { get; set; }

    public int PayrollRunId { get; set; }

    public PayrollRun? PayrollRun { get; set; }

    [Required]
    [MaxLength(60)]
    public string StaffId { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string EmployeeName { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(50)]
    public string? EmploymentType { get; set; }

    public decimal BaseSalary { get; set; }

    public decimal OvertimeAmount { get; set; }

    public decimal DeductionsAmount { get; set; }

    public decimal? TaxableAllowances { get; set; }

    public decimal? NonTaxableAllowances { get; set; }

    public decimal? RecurringDeductions { get; set; }

    public decimal? BonusAmount { get; set; }

    public decimal? AbsenceDeduction { get; set; }

    public decimal? SalaryAdvance { get; set; }

    public decimal? OtherDeductions { get; set; }

    public decimal? GrossPay { get; set; }

    public decimal? TaxableIncome { get; set; }

    public decimal? IncomeTax { get; set; }

    public decimal? EmployeePension { get; set; }

    public decimal? EmployerPension { get; set; }

    public decimal? NetPay { get; set; }

    public bool? IsPensionEligible { get; set; }

    [MaxLength(100)]
    public string? BankNameSnapshot { get; set; }

    public byte[]? BankAccountCiphertextSnapshot { get; set; }

    public byte[]? BankAccountNonceSnapshot { get; set; }

    public byte[]? BankAccountTagSnapshot { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}

public sealed class PayrollRunTaxBracketSnapshot : ISoftDeletable
{
    public int Id { get; set; }

    public int PayrollRunId { get; set; }

    public PayrollRun? PayrollRun { get; set; }

    public DateTimeOffset EffectiveAtUtc { get; set; }

    public decimal LowerBound { get; set; }

    public decimal? UpperBound { get; set; }

    public decimal RatePercent { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
