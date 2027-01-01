namespace SchoolBackend.Services;

public sealed record PayrollTaxBracketRate(
    decimal LowerBound,
    decimal? UpperBound,
    decimal RatePercent);

public sealed record PayrollCalculationInput(
    decimal BasicSalary,
    decimal TaxableAllowances,
    decimal NonTaxableAllowances,
    decimal Overtime,
    decimal Bonus,
    decimal RecurringDeductions,
    decimal AbsenceDeduction,
    decimal SalaryAdvance,
    decimal OtherDeductions,
    bool IsPensionEligible,
    decimal EmployeePensionRatePercent,
    decimal EmployerPensionRatePercent,
    IReadOnlyList<PayrollTaxBracketRate> TaxBrackets);

public sealed record PayrollCalculationResult(
    decimal GrossPay,
    decimal TaxableIncome,
    decimal IncomeTax,
    decimal EmployeePension,
    decimal EmployerPension,
    decimal RecurringDeductions,
    decimal AbsenceDeduction,
    decimal SalaryAdvance,
    decimal OtherDeductions,
    decimal NetPay);

public sealed class PayrollTaxConfigurationException(string message) : Exception(message)
{
}

public sealed class PayrollCalculationException(string message) : Exception(message)
{
}

public static class PayrollCalculator
{
    public static PayrollCalculationResult Calculate(PayrollCalculationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var brackets = ValidateTaxBrackets(input.TaxBrackets);
        ValidateRate(input.EmployeePensionRatePercent, "Employee pension rate");
        ValidateRate(input.EmployerPensionRatePercent, "Employer pension rate");

        var basicSalary = Money(input.BasicSalary, "Basic salary", mustBePositive: true);
        var taxableAllowances = Money(input.TaxableAllowances, "Taxable allowances");
        var nonTaxableAllowances = Money(input.NonTaxableAllowances, "Non-taxable allowances");
        var overtime = Money(input.Overtime, "Overtime");
        var bonus = Money(input.Bonus, "Bonus");
        var recurringDeductions = Money(input.RecurringDeductions, "Recurring deductions");
        var absenceDeduction = Money(input.AbsenceDeduction, "Absence deduction");
        var salaryAdvance = Money(input.SalaryAdvance, "Salary advance");
        var otherDeductions = Money(input.OtherDeductions, "Other deductions");

        var grossPay = RoundMoney(
            basicSalary + taxableAllowances + nonTaxableAllowances + overtime + bonus);
        var taxableIncome = RoundMoney(basicSalary + taxableAllowances + overtime + bonus);
        var incomeTax = CalculateTax(taxableIncome, brackets);
        var employeePension = input.IsPensionEligible
            ? RoundMoney(basicSalary * input.EmployeePensionRatePercent / 100m)
            : 0m;
        var employerPension = input.IsPensionEligible
            ? RoundMoney(basicSalary * input.EmployerPensionRatePercent / 100m)
            : 0m;
        var netPay = RoundMoney(
            grossPay -
            incomeTax -
            employeePension -
            recurringDeductions -
            absenceDeduction -
            salaryAdvance -
            otherDeductions);

        if (netPay < 0)
            throw new PayrollCalculationException("Payroll deductions cannot result in negative net pay.");

        return new PayrollCalculationResult(
            grossPay,
            taxableIncome,
            incomeTax,
            employeePension,
            employerPension,
            recurringDeductions,
            absenceDeduction,
            salaryAdvance,
            otherDeductions,
            netPay);
    }

    public static IReadOnlyList<PayrollTaxBracketRate> ValidateTaxBrackets(
        IReadOnlyList<PayrollTaxBracketRate> taxBrackets)
    {
        if (taxBrackets is null || taxBrackets.Count == 0)
            throw new PayrollTaxConfigurationException("Income tax brackets are not configured.");

        var brackets = taxBrackets.OrderBy(bracket => bracket.LowerBound).ToArray();
        if (brackets[0].LowerBound != 0m)
            throw new PayrollTaxConfigurationException("The first tax bracket must start at zero.");

        for (var index = 0; index < brackets.Length; index++)
        {
            var bracket = brackets[index];
            if (bracket.LowerBound < 0m ||
                (bracket.UpperBound.HasValue && bracket.UpperBound.Value <= bracket.LowerBound))
            {
                throw new PayrollTaxConfigurationException("Tax bracket bounds must be increasing and non-negative.");
            }

            if (bracket.RatePercent < 0m || bracket.RatePercent > 100m)
                throw new PayrollTaxConfigurationException("Tax bracket rates must be between zero and one hundred percent.");

            var isLastBracket = index == brackets.Length - 1;
            if (isLastBracket && bracket.UpperBound.HasValue)
                throw new PayrollTaxConfigurationException("The final tax bracket must have no upper limit.");
            if (!isLastBracket && !bracket.UpperBound.HasValue)
                throw new PayrollTaxConfigurationException("Only the final tax bracket may have no upper limit.");
            if (!isLastBracket && bracket.UpperBound != brackets[index + 1].LowerBound)
                throw new PayrollTaxConfigurationException("Tax brackets must be contiguous without gaps or overlaps.");
        }

        return brackets;
    }

    private static decimal CalculateTax(
        decimal taxableIncome,
        IReadOnlyList<PayrollTaxBracketRate> brackets)
    {
        var totalTax = 0m;
        foreach (var bracket in brackets)
        {
            if (taxableIncome <= bracket.LowerBound)
                break;

            var taxableInBracket = bracket.UpperBound.HasValue
                ? Math.Min(taxableIncome, bracket.UpperBound.Value) - bracket.LowerBound
                : taxableIncome - bracket.LowerBound;
            totalTax += taxableInBracket * bracket.RatePercent / 100m;
        }

        return RoundMoney(totalTax);
    }

    private static void ValidateRate(decimal ratePercent, string name)
    {
        if (ratePercent < 0m || ratePercent > 100m)
            throw new PayrollCalculationException($"{name} must be between zero and one hundred percent.");
    }

    private static decimal Money(decimal amount, string name, bool mustBePositive = false)
    {
        if (amount < 0m || (mustBePositive && amount == 0m))
        {
            var requirement = mustBePositive ? "greater than zero" : "zero or greater";
            throw new PayrollCalculationException($"{name} must be {requirement}.");
        }

        return RoundMoney(amount);
    }

    private static decimal RoundMoney(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
