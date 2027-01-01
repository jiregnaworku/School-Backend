using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public sealed class PayrollAuditLog
{
    public int Id { get; set; }

    public int? ActorUserId { get; set; }

    [MaxLength(60)]
    public string? ActorStaffId { get; set; }

    [Required]
    [MaxLength(80)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string EntityType { get; set; } = string.Empty;

    [Required]
    [MaxLength(80)]
    public string EntityId { get; set; } = string.Empty;

    public DateTimeOffset OccurredAtUtc { get; set; }

    public string? Details { get; set; }
}
