using System.ComponentModel.DataAnnotations;

namespace SchoolBackend.Dtos;

/// <summary>Employee identity and saved payroll profile shown to an accountant.</summary>
public sealed record PayrollEmployeeResponse(
    string StaffId,
    string FullName,
    string Role,
    string? Department,
    string? EmploymentType,
    bool IsActive,
    decimal? MonthlySalary,
    decimal? TaxableAllowance,
    decimal? NonTaxableAllowance,
    bool? RecurringDeductionsRecorded,
    IReadOnlyList<PayrollRecurringDeductionResponse>? RecurringDeductions,
    bool? IsPensionEligible,
    string? BankName,
    bool HasBankAccountNumber);

/// <summary>A recurring deduction saved on an employee's salary profile.</summary>
public sealed record PayrollRecurringDeductionResponse(int Id, string Name, decimal Amount);

/// <summary>One employee's saved calculation within a payroll run.</summary>
public sealed record PayrollEntryResponse(
    int Id,
    string StaffId,
    string EmployeeName,
    string Role,
    string? Department,
    string? EmploymentType,
    decimal BaseSalary,
    decimal OvertimeAmount,
    decimal DeductionsAmount,
    decimal NetPay,
    decimal? TaxableAllowances,
    decimal? NonTaxableAllowances,
    decimal? RecurringDeductions,
    decimal? BonusAmount,
    decimal? AbsenceDeduction,
    decimal? SalaryAdvance,
    decimal? OtherDeductions,
    decimal? GrossPay,
    decimal? TaxableIncome,
    decimal? IncomeTax,
    decimal? EmployeePension,
    decimal? EmployerPension,
    bool? IsPensionEligible);

/// <summary>A monthly payroll run and its saved calculation totals.</summary>
public sealed record PayrollRunResponse(
    int Id,
    string Period,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? PaidAtUtc,
    string? PaidBankReference,
    DateTimeOffset? ReturnedAtUtc,
    string? ReturnComment,
    DateTimeOffset? TaxSettingsEffectiveAtUtc,
    DateTimeOffset? PensionSettingsEffectiveAtUtc,
    decimal? EmployeePensionRatePercent,
    decimal? EmployerPensionRatePercent,
    decimal TotalBaseSalary,
    decimal TotalOvertime,
    decimal TotalDeductions,
    decimal? TotalGrossPay,
    decimal? TotalIncomeTax,
    decimal? TotalEmployeePension,
    decimal? TotalEmployerPension,
    decimal TotalNetPay,
    IReadOnlyList<PayrollEntryResponse> Entries);

/// <summary>A compact payroll run row for Director review.</summary>
public sealed record PayrollRunSummaryResponse(
    int Id,
    string Period,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? PaidAtUtc,
    string? ReturnComment,
    decimal? TotalNetPay);

/// <summary>A signed-in staff member's own payslip.</summary>
public sealed record EmployeePayslipResponse(
    string Period,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? PaidAtUtc,
    PayrollEntryResponse Entry);

/// <summary>Monthly payroll totals and the effective settings used for the run.</summary>
public sealed record PayrollMonthlyReportResponse(
    string Period,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? PaidAtUtc,
    DateTimeOffset? TaxSettingsEffectiveAtUtc,
    DateTimeOffset? PensionSettingsEffectiveAtUtc,
    int EmployeeCount,
    decimal TotalBaseSalary,
    decimal? TotalGrossPay,
    decimal? TotalIncomeTax,
    decimal? TotalEmployeePension,
    decimal? TotalEmployerPension,
    decimal TotalDeductions,
    decimal TotalNetPay);

/// <summary>One employee's taxable income and income tax in a payroll period.</summary>
public sealed record PayrollTaxReportEntryResponse(
    string StaffId,
    string EmployeeName,
    decimal? TaxableIncome,
    decimal? IncomeTax);

/// <summary>Payroll tax totals and employee-level tax amounts.</summary>
public sealed record PayrollTaxReportResponse(
    string Period,
    string Status,
    DateTimeOffset? TaxSettingsEffectiveAtUtc,
    decimal? TotalTaxableIncome,
    decimal? TotalIncomeTax,
    IReadOnlyList<PayrollTaxReportEntryResponse> Entries);

/// <summary>One employee's pension eligibility and contributions in a payroll period.</summary>
public sealed record PayrollPensionReportEntryResponse(
    string StaffId,
    string EmployeeName,
    bool? IsPensionEligible,
    decimal? BasicSalary,
    decimal? EmployeePension,
    decimal? EmployerPension);

/// <summary>Payroll pension totals and employee-level contributions.</summary>
public sealed record PayrollPensionReportResponse(
    string Period,
    string Status,
    DateTimeOffset? PensionSettingsEffectiveAtUtc,
    decimal? EmployeeRatePercent,
    decimal? EmployerRatePercent,
    decimal? TotalEmployeePension,
    decimal? TotalEmployerPension,
    IReadOnlyList<PayrollPensionReportEntryResponse> Entries);

/// <summary>Creates a payroll run for one calendar month.</summary>
public sealed record CreatePayrollRunRequest
{
    [Required]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$")]
    public required string Period { get; init; }
}

/// <summary>Saves an employee's recurring salary profile.</summary>
public sealed record SetPayrollSalaryRequest
{
    [Range(typeof(decimal), "0.01", "999999999")]
    public required decimal MonthlySalary { get; init; }

    [Required]
    [Range(typeof(decimal), "0", "999999999")]
    public required decimal? TaxableAllowance { get; init; }

    [Required]
    [Range(typeof(decimal), "0", "999999999")]
    public required decimal? NonTaxableAllowance { get; init; }

    [Required]
    public required bool? RecurringDeductionsRecorded { get; init; }

    [Required]
    public required IReadOnlyList<SetPayrollRecurringDeductionRequest> RecurringDeductions { get; init; }

    [Required]
    public required bool? IsPensionEligible { get; init; }

    public required bool IsActive { get; init; }

    [MaxLength(100)]
    public string? BankName { get; init; }

    [MaxLength(64)]
    public string? BankAccountNumber { get; init; }

    public bool ClearBankAccountNumber { get; init; }
}

/// <summary>One recurring deduction supplied with a salary profile.</summary>
public sealed record SetPayrollRecurringDeductionRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public required decimal Amount { get; init; }
}

/// <summary>Updates draft-only monthly payroll amounts for one employee.</summary>
public sealed record UpdatePayrollEntryRequest
{
    [Range(typeof(decimal), "0", "999999999")]
    public required decimal OvertimeAmount { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public required decimal BonusAmount { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public required decimal AbsenceDeduction { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public required decimal SalaryAdvance { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public required decimal OtherDeductions { get; init; }
}

/// <summary>Records an externally completed salary payment without initiating a transfer.</summary>
public sealed record MarkPayrollPaidRequest
{
    [Required]
    public required DateTimeOffset PaidAtUtc { get; init; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public required string BankReference { get; init; }
}

/// <summary>Returns a draft payroll run to the Accountant with a review comment.</summary>
public sealed record ReturnPayrollRequest
{
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public required string Comment { get; init; }
}

/// <summary>A configured income-tax bracket.</summary>
public sealed record PayrollTaxBracketResponse(
    decimal LowerBound,
    decimal? UpperBound,
    decimal RatePercent);

/// <summary>A versioned set of tax brackets with its effective date.</summary>
public sealed record PayrollTaxBracketSetResponse(
    DateTimeOffset EffectiveAtUtc,
    IReadOnlyList<PayrollTaxBracketResponse> Brackets);

/// <summary>Versioned employee and employer pension contribution rates.</summary>
public sealed record PayrollPensionRateResponse(
    int Id,
    DateTimeOffset EffectiveAtUtc,
    decimal EmployeeRatePercent,
    decimal EmployerRatePercent);

/// <summary>Available effective-dated payroll tax and pension settings.</summary>
public sealed record PayrollSettingsResponse(
    IReadOnlyList<PayrollTaxBracketSetResponse> TaxBracketSets,
    IReadOnlyList<PayrollPensionRateResponse> PensionRates);

/// <summary>One bracket included in a tax table setting.</summary>
public sealed record SetPayrollTaxBracketRequest
{
    [Range(typeof(decimal), "0", "999999999")]
    public required decimal LowerBound { get; init; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal? UpperBound { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal RatePercent { get; init; }
}

/// <summary>Creates or replaces an effective-dated income-tax bracket set.</summary>
public sealed record SetPayrollTaxBracketsRequest
{
    [Required]
    public required DateTimeOffset EffectiveAtUtc { get; init; }

    [Required]
    [MinLength(1)]
    public required IReadOnlyList<SetPayrollTaxBracketRequest> Brackets { get; init; }
}

/// <summary>Creates or replaces effective-dated pension contribution rates.</summary>
public sealed record SetPayrollPensionRateRequest
{
    [Required]
    public required DateTimeOffset EffectiveAtUtc { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal EmployeeRatePercent { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal EmployerRatePercent { get; init; }
}

/// <summary>Authenticated user metadata included in payroll audit entries.</summary>
public sealed record PayrollActor(int UserId, string StaffId);
