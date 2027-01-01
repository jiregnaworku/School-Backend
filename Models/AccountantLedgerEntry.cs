using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public sealed class AccountantLedgerEntry : ISoftDeletable
{
    public int Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string Type { get; set; } = string.Empty;

    [Required]
    [MaxLength(40)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    [Required]
    [MaxLength(30)]
    public string PaymentMethod { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Reference { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
