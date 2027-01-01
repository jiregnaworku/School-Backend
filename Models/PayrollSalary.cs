using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public sealed class PayrollSalary : ISoftDeletable
{
    public int Id { get; set; }

    [Required]
    [MaxLength(60)]
    public string StaffId { get; set; } = string.Empty;

    public decimal MonthlySalary { get; set; }

    public decimal? TaxableAllowance { get; set; }

    public decimal? NonTaxableAllowance { get; set; }

    public bool? RecurringDeductionsRecorded { get; set; }

    public bool? IsPensionEligible { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(100)]
    public string? BankName { get; set; }

    public byte[]? BankAccountCiphertext { get; set; }

    public byte[]? BankAccountNonce { get; set; }

    public byte[]? BankAccountTag { get; set; }

    public List<PayrollRecurringDeduction> RecurringDeductions { get; set; } = new();

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
