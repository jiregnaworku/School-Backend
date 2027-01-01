using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public class StudentIdCardMetadata : ISoftDeletable
{
    public int StudentDbId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    [Required]
    [MaxLength(64)]
    public string VerificationToken { get; set; } = string.Empty;

    public int GenerationCount { get; set; }

    public int ReprintCount { get; set; }

    public DateTime? FirstGeneratedAtUtc { get; set; }

    public DateTime? LastGeneratedAtUtc { get; set; }

    public DateTime? LastPrintedAtUtc { get; set; }

    public Student? Student { get; set; }
}
