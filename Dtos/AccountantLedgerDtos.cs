using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Dtos;

/// <summary>Information recorded for a school expense payment.</summary>
public sealed record CreateExpenseRequest
{
    [Required]
    [RegularExpression("^(Rent|Utilities|Books|Supplies|Maintenance|Other)$")]
    public required string Category { get; init; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public required string Description { get; init; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public required decimal Amount { get; init; }

    [Required]
    [RegularExpression("^(Cash|Petty Cash|Bank Transfer|Mobile Money|Cheque|Other)$")]
    public required string PaymentMethod { get; init; }

    [MaxLength(100)]
    public string? Reference { get; init; }
}

/// <summary>Information recorded when petty cash is funded.</summary>
public sealed record AddPettyCashFundingRequest
{
    [Range(typeof(decimal), "0.01", "999999999")]
    public required decimal Amount { get; init; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public required string Description { get; init; }

    [Required]
    [RegularExpression("^(Cash|Bank Transfer|Other)$")]
    public required string PaymentMethod { get; init; }

    [MaxLength(100)]
    public string? Reference { get; init; }
}

/// <summary>A school expense recorded in the ledger.</summary>
public sealed record ExpenseResponse(
    int Id,
    string Category,
    string Description,
    decimal Amount,
    string PaymentMethod,
    string? Reference,
    DateTimeOffset PaidAtUtc);

/// <summary>A petty-cash inflow or an expense paid from petty cash.</summary>
public sealed record PettyCashTransactionResponse(
    int Id,
    string Type,
    string Description,
    decimal Amount,
    string PaymentMethod,
    string? Reference,
    DateTimeOffset OccurredAtUtc);

/// <summary>Current petty-cash balance and its transaction history.</summary>
public sealed record PettyCashSummaryResponse(
    decimal Balance,
    IReadOnlyList<PettyCashTransactionResponse> Transactions);
