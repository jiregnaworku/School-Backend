using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Dtos;

/// <summary>Information recorded for a tuition payment.</summary>
public sealed record CreateStudentPaymentRequest
{
    [Range(typeof(decimal), "0.01", "999999999")]
    public required decimal Amount { get; init; }

    [Range(1, 12)]
    public required int MonthsCovered { get; init; }

    [Required]
    [RegularExpression("^(Cash|Bank Transfer|Mobile Money|Other)$")]
    public required string PaymentMethod { get; init; }

    [MaxLength(100)]
    public string? Reference { get; init; }
}

/// <summary>Payment and student information printed on a receipt.</summary>
public sealed record StudentPaymentResponse(
    int Id,
    int StudentDbId,
    string StudentId,
    string StudentName,
    string? AcademicYear,
    string? Branch,
    string? Grade,
    string? Section,
    string ReceiptNumber,
    decimal Amount,
    int MonthsCovered,
    string PaymentMethod,
    string? Reference,
    DateTimeOffset PaidAtUtc);
