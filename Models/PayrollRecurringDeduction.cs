using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public sealed class PayrollRecurringDeduction : ISoftDeletable
{
    public int Id { get; set; }

    public int PayrollSalaryId { get; set; }

    public PayrollSalary? PayrollSalary { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
