using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Models;

public sealed class PayrollTaxBracket : ISoftDeletable
{
    public int Id { get; set; }

    public DateTimeOffset EffectiveAtUtc { get; set; }

    public decimal LowerBound { get; set; }

    public decimal? UpperBound { get; set; }

    public decimal RatePercent { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
