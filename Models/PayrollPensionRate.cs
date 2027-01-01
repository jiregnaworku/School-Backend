namespace SchoolBackend.Models;

public sealed class PayrollPensionRate : ISoftDeletable
{
    public int Id { get; set; }

    public DateTimeOffset EffectiveAtUtc { get; set; }

    public decimal EmployeeRatePercent { get; set; }

    public decimal EmployerRatePercent { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }
}
