using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public class StudentPayment : ISoftDeletable
{
    public int Id { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public int StudentDbId { get; set; }

    public Student? Student { get; set; }

    [Required]
    [MaxLength(40)]
    public string ReceiptNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public int MonthsCovered { get; set; }

    [Required]
    [MaxLength(30)]
    public string PaymentMethod { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Reference { get; set; }

    public DateTimeOffset PaidAtUtc { get; set; }

    public DateTimeOffset RecordedAtUtc { get; set; }
}
