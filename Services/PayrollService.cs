using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Services;

public sealed class PayrollService : IPayrollService
{
    private const string DraftStatus = "Draft";
    private const string ApprovedStatus = "Approved";
    private const string PaidStatus = "Paid";

    private readonly AppDbContext _db;
    private readonly IAccountNumberProtector _accountNumberProtector;

    public PayrollService(AppDbContext db, IAccountNumberProtector accountNumberProtector)
    {
        _db = db;
        _accountNumberProtector = accountNumberProtector;
    }

    public async Task<IReadOnlyList<PayrollEmployeeResponse>> GetEmployeesAsync(
        CancellationToken cancellationToken)
    {
        var teachers = await _db.Teachers
            .AsNoTracking()
            .Select(teacher => new
            {
                teacher.StaffId,
                FullName = teacher.FullName ?? (teacher.FirstName + " " + teacher.LastName),
                teacher.Department,
                teacher.EmploymentType,
                teacher.IsActive
            })
            .ToListAsync(cancellationToken);

        var users = await _db.Users
            .AsNoTracking()
            .Where(user => user.Role != "student")
            .Select(user => new
            {
                user.StaffId,
                FullName = user.FirstName + " " + user.LastName,
                user.Role,
                user.IsActive
            })
            .ToListAsync(cancellationToken);

        var profiles = await _db.PayrollSalaries
            .AsNoTracking()
            .Include(profile => profile.RecurringDeductions)
            .ToListAsync(cancellationToken);
        var profilesByStaffId = profiles
            .GroupBy(profile => profile.StaffId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var usersByStaffId = users
            .GroupBy(user => user.StaffId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var employees = new Dictionary<string, EmployeeIdentity>(StringComparer.OrdinalIgnoreCase);

        foreach (var teacher in teachers)
        {
            usersByStaffId.TryGetValue(teacher.StaffId, out var user);
            employees.TryAdd(
                teacher.StaffId,
                new EmployeeIdentity(
                    teacher.StaffId,
                    teacher.FullName.Trim(),
                    user?.Role ?? "teacher",
                    teacher.Department,
                    teacher.EmploymentType,
                    teacher.IsActive && (user?.IsActive ?? true)));
        }

        foreach (var user in users)
        {
            employees.TryAdd(
                user.StaffId,
                new EmployeeIdentity(
                    user.StaffId,
                    user.FullName.Trim(),
                    user.Role,
                    null,
                    "Staff",
                    user.IsActive));
        }

        return employees.Values
            .Select(employee =>
            {
                profilesByStaffId.TryGetValue(employee.StaffId, out var profile);
                var deductionsRecorded = profile?.RecurringDeductionsRecorded;
                return new PayrollEmployeeResponse(
                    employee.StaffId,
                    employee.FullName,
                    employee.Role,
                    employee.Department,
                    employee.EmploymentType,
                    employee.IsActive && (profile?.IsActive ?? true),
                    profile?.MonthlySalary,
                    profile?.TaxableAllowance,
                    profile?.NonTaxableAllowance,
                    deductionsRecorded,
                    deductionsRecorded == true
                        ? profile!.RecurringDeductions
                            .Where(deduction => !deduction.IsDeleted)
                            .OrderBy(deduction => deduction.Name)
                            .Select(deduction => new PayrollRecurringDeductionResponse(
                                deduction.Id,
                                deduction.Name,
                                deduction.Amount))
                            .ToList()
                        : null,
                    profile?.IsPensionEligible,
                    profile?.BankName,
                    profile?.BankAccountCiphertext is not null &&
                    profile.BankAccountNonce is not null &&
                    profile.BankAccountTag is not null);
            })
            .OrderBy(employee => employee.FullName)
            .ToList();
    }

    public async Task<PayrollEmployeeResponse?> SetSalaryAsync(
        string staffId,
        SetPayrollSalaryRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var employee = (await GetEmployeesAsync(cancellationToken))
            .FirstOrDefault(candidate => candidate.StaffId.Equals(
                staffId,
                StringComparison.OrdinalIgnoreCase));
        if (employee is null)
            return null;

        var deductions = request.RecurringDeductions;
        ValidateSalaryProfileRequest(request, deductions);

        var profile = await _db.PayrollSalaries
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                item => item.StaffId == employee.StaffId,
                cancellationToken);
        var isNewProfile = profile is null;
        if (profile is null)
        {
            profile = new PayrollSalary
            {
                StaffId = employee.StaffId
            };
            _db.PayrollSalaries.Add(profile);
        }

        var previousProfile = new
        {
            profile.MonthlySalary,
            profile.TaxableAllowance,
            profile.NonTaxableAllowance,
            profile.IsActive,
            profile.IsPensionEligible,
            profile.RecurringDeductionsRecorded,
            BankAccountNumberRecorded = profile.BankAccountCiphertext is not null
        };

        profile.MonthlySalary = RoundMoney(request.MonthlySalary);
        profile.TaxableAllowance = RoundMoney(request.TaxableAllowance!.Value);
        profile.NonTaxableAllowance = RoundMoney(request.NonTaxableAllowance!.Value);
        profile.RecurringDeductionsRecorded = request.RecurringDeductionsRecorded;
        profile.IsPensionEligible = request.IsPensionEligible;
        profile.IsActive = request.IsActive;
        profile.BankName = NormalizeText(request.BankName);
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        profile.IsDeleted = false;
        profile.DeletedAtUtc = null;

        if (request.ClearBankAccountNumber)
        {
            profile.BankAccountCiphertext = null;
            profile.BankAccountNonce = null;
            profile.BankAccountTag = null;
        }
        else if (!string.IsNullOrWhiteSpace(request.BankAccountNumber))
        {
            var accountNumber = request.BankAccountNumber.Trim();
            var protectedAccount = _accountNumberProtector.Protect(accountNumber);
            profile.BankAccountCiphertext = protectedAccount.Ciphertext;
            profile.BankAccountNonce = protectedAccount.Nonce;
            profile.BankAccountTag = protectedAccount.Tag;
        }

        var existingDeductions = await _db.PayrollRecurringDeductions
            .IgnoreQueryFilters()
            .Where(deduction => deduction.PayrollSalaryId == profile.Id)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        foreach (var existingDeduction in existingDeductions.Where(deduction => !deduction.IsDeleted))
        {
            existingDeduction.IsDeleted = true;
            existingDeduction.DeletedAtUtc = now;
        }

        if (request.RecurringDeductionsRecorded == true)
        {
            foreach (var deduction in deductions)
            {
                _db.PayrollRecurringDeductions.Add(new PayrollRecurringDeduction
                {
                    PayrollSalary = profile,
                    Name = deduction.Name.Trim(),
                    Amount = RoundMoney(deduction.Amount)
                });
            }
        }

        await WriteAuditAsync(
            actor,
            isNewProfile ? "SalaryProfileCreated" : "SalaryProfileUpdated",
            "PayrollSalary",
            employee.StaffId,
            new
            {
                Before = previousProfile,
                After = new
                {
                    profile.MonthlySalary,
                    profile.TaxableAllowance,
                    profile.NonTaxableAllowance,
                    profile.IsActive,
                    profile.IsPensionEligible,
                    profile.RecurringDeductionsRecorded,
                    BankAccountNumberRecorded = profile.BankAccountCiphertext is not null,
                    BankAccountNumberChanged =
                        request.ClearBankAccountNumber ||
                        !string.IsNullOrWhiteSpace(request.BankAccountNumber),
                    RecurringDeductionCount = deductions.Count
                }
            });

        await _db.SaveChangesAsync(cancellationToken);
        return (await GetEmployeesAsync(cancellationToken))
            .FirstOrDefault(candidate => candidate.StaffId.Equals(
                employee.StaffId,
                StringComparison.OrdinalIgnoreCase));
    }

    public async Task<PayrollRunResponse?> GetRunAsync(
        string period,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(payrollRun => payrollRun.Entries)
            .Include(payrollRun => payrollRun.TaxBracketSnapshots)
            .FirstOrDefaultAsync(payrollRun => payrollRun.Period == period, cancellationToken);
        return run is null ? null : ToResponse(run);
    }

    public async Task<PayrollRunResponse?> GetDirectorRunAsync(
        int runId,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .AsNoTracking()
            .Include(payrollRun => payrollRun.Entries)
            .Include(payrollRun => payrollRun.TaxBracketSnapshots)
            .FirstOrDefaultAsync(payrollRun => payrollRun.Id == runId, cancellationToken);
        return run is null ? null : ToResponse(run);
    }

    public async Task<IReadOnlyList<PayrollRunSummaryResponse>> GetDirectorRunsAsync(
        CancellationToken cancellationToken)
    {
        var runs = await _db.PayrollRuns
            .AsNoTracking()
            .Include(payrollRun => payrollRun.Entries)
            .OrderByDescending(payrollRun => payrollRun.Period)
            .ToListAsync(cancellationToken);

        return runs.Select(run =>
        {
            var response = ToResponse(run);
            return new PayrollRunSummaryResponse(
                response.Id,
                response.Period,
                response.Status,
                response.CreatedAtUtc,
                response.ApprovedAtUtc,
                response.PaidAtUtc,
                response.ReturnComment,
                response.TotalNetPay);
        }).ToList();
    }

    public async Task<PayrollRunResponse> CreateRunAsync(
        CreatePayrollRunRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var existingRun = await _db.PayrollRuns
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(run => run.Period == request.Period, cancellationToken);
        if (existingRun is not null)
            throw new PayrollConflictException($"A payroll run already exists for {request.Period}.");

        var periodStart = GetPeriodStart(request.Period);
        var configuredTaxRows = await _db.PayrollTaxBrackets
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var taxRows = configuredTaxRows
            .Where(bracket => bracket.EffectiveAtUtc <= periodStart)
            .OrderByDescending(bracket => bracket.EffectiveAtUtc)
            .ThenBy(bracket => bracket.LowerBound)
            .ToList();
        if (taxRows.Count == 0)
            throw new PayrollTaxConfigurationException(
                $"Tax brackets effective by {request.Period} must be configured before payroll can be calculated.");

        var taxEffectiveAt = taxRows[0].EffectiveAtUtc;
        var activeTaxRows = taxRows
            .Where(bracket => bracket.EffectiveAtUtc == taxEffectiveAt)
            .ToList();
        var taxBrackets = PayrollCalculator.ValidateTaxBrackets(activeTaxRows
            .Select(bracket => new PayrollTaxBracketRate(
                bracket.LowerBound,
                bracket.UpperBound,
                bracket.RatePercent))
            .ToList());

        var pensionRate = (await _db.PayrollPensionRates
            .AsNoTracking()
            .ToListAsync(cancellationToken))
            .Where(rate => rate.EffectiveAtUtc <= periodStart)
            .OrderByDescending(rate => rate.EffectiveAtUtc)
            .FirstOrDefault();
        if (pensionRate is null)
            throw new PayrollValidationException(
                $"Pension rates effective by {request.Period} must be configured before payroll can be calculated.");

        var employees = (await GetEmployeesAsync(cancellationToken))
            .Where(employee => employee.IsActive)
            .ToList();
        if (employees.Count == 0)
            throw new PayrollValidationException("No active employees are available for this payroll period.");

        var incompleteEmployees = employees
            .Where(employee =>
                employee.MonthlySalary is null ||
                employee.TaxableAllowance is null ||
                employee.NonTaxableAllowance is null ||
                employee.RecurringDeductionsRecorded is null ||
                employee.IsPensionEligible is null)
            .Select(employee => employee.FullName)
            .ToList();
        if (incompleteEmployees.Count > 0)
        {
            throw new PayrollValidationException(
                $"Complete salary profile fields marked 'not recorded' before payroll calculation. Missing: {string.Join(", ", incompleteEmployees)}.");
        }

        var activeStaffIds = employees.Select(employee => employee.StaffId).ToList();
        var salaryProfiles = await _db.PayrollSalaries
            .AsNoTracking()
            .Where(profile => activeStaffIds.Contains(profile.StaffId))
            .ToListAsync(cancellationToken);
        var salaryProfilesByStaffId = salaryProfiles.ToDictionary(
            profile => profile.StaffId,
            StringComparer.OrdinalIgnoreCase);

        var run = new PayrollRun
        {
            Period = request.Period,
            Status = DraftStatus,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedByUserId = actor.UserId,
            TaxSettingsEffectiveAtUtc = taxEffectiveAt,
            PensionSettingsEffectiveAtUtc = pensionRate.EffectiveAtUtc,
            EmployeePensionRatePercent = pensionRate.EmployeeRatePercent,
            EmployerPensionRatePercent = pensionRate.EmployerRatePercent,
            TaxBracketSnapshots = activeTaxRows.Select(bracket => new PayrollRunTaxBracketSnapshot
            {
                EffectiveAtUtc = bracket.EffectiveAtUtc,
                LowerBound = bracket.LowerBound,
                UpperBound = bracket.UpperBound,
                RatePercent = bracket.RatePercent
            }).ToList()
        };

        foreach (var employee in employees)
        {
            var recurringDeductions = employee.RecurringDeductions ?? Array.Empty<PayrollRecurringDeductionResponse>();
            var recurringTotal = recurringDeductions.Sum(deduction => deduction.Amount);
            salaryProfilesByStaffId.TryGetValue(employee.StaffId, out var salaryProfile);
            var entry = new PayrollEntry
            {
                StaffId = employee.StaffId,
                EmployeeName = employee.FullName,
                Role = employee.Role,
                Department = employee.Department,
                EmploymentType = employee.EmploymentType,
                BaseSalary = employee.MonthlySalary!.Value,
                TaxableAllowances = employee.TaxableAllowance!.Value,
                NonTaxableAllowances = employee.NonTaxableAllowance!.Value,
                RecurringDeductions = recurringTotal,
                OvertimeAmount = 0m,
                BonusAmount = 0m,
                AbsenceDeduction = 0m,
                SalaryAdvance = 0m,
                OtherDeductions = 0m,
                IsPensionEligible = employee.IsPensionEligible,
                BankNameSnapshot = salaryProfile?.BankName,
                BankAccountCiphertextSnapshot = salaryProfile?.BankAccountCiphertext?.ToArray(),
                BankAccountNonceSnapshot = salaryProfile?.BankAccountNonce?.ToArray(),
                BankAccountTagSnapshot = salaryProfile?.BankAccountTag?.ToArray()
            };
            ApplyCalculation(entry, taxBrackets, pensionRate);
            run.Entries.Add(entry);
        }

        _db.PayrollRuns.Add(run);
        await WriteAuditAsync(
            actor,
            "PayrollDraftCreated",
            "PayrollRun",
            run.Period,
            new { run.Period, EmployeeCount = run.Entries.Count });
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(run);
    }

    public async Task<PayrollRunResponse?> UpdateEntryAsync(
        int runId,
        int entryId,
        UpdatePayrollEntryRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .Include(payrollRun => payrollRun.Entries)
            .Include(payrollRun => payrollRun.TaxBracketSnapshots)
            .FirstOrDefaultAsync(payrollRun => payrollRun.Id == runId, cancellationToken);
        if (run is null)
            return null;
        if (!string.Equals(run.Status, DraftStatus, StringComparison.Ordinal))
            throw new PayrollConflictException("Only draft payroll runs can be changed.");

        var entry = run.Entries.FirstOrDefault(item => item.Id == entryId);
        if (entry is null)
            return null;
        if (run.EmployeePensionRatePercent is null || run.EmployerPensionRatePercent is null)
            throw new PayrollValidationException("Pension settings are not recorded for this payroll run.");

        var before = new
        {
            entry.OvertimeAmount,
            entry.BonusAmount,
            entry.AbsenceDeduction,
            entry.SalaryAdvance,
            entry.OtherDeductions,
            entry.NetPay
        };
        entry.OvertimeAmount = request.OvertimeAmount;
        entry.BonusAmount = request.BonusAmount;
        entry.AbsenceDeduction = request.AbsenceDeduction;
        entry.SalaryAdvance = request.SalaryAdvance;
        entry.OtherDeductions = request.OtherDeductions;

        var taxBrackets = PayrollCalculator.ValidateTaxBrackets(run.TaxBracketSnapshots
            .Where(snapshot => !snapshot.IsDeleted)
            .Select(snapshot => new PayrollTaxBracketRate(
                snapshot.LowerBound,
                snapshot.UpperBound,
                snapshot.RatePercent))
            .ToList());
        var pensionRate = new PayrollPensionRate
        {
            EmployeeRatePercent = run.EmployeePensionRatePercent.Value,
            EmployerRatePercent = run.EmployerPensionRatePercent.Value
        };
        ApplyCalculation(entry, taxBrackets, pensionRate);

        await WriteAuditAsync(
            actor,
            "PayrollEntryUpdated",
            "PayrollEntry",
            entry.Id.ToString(CultureInfo.InvariantCulture),
            new
            {
                Before = before,
                After = new
                {
                    entry.OvertimeAmount,
                    entry.BonusAmount,
                    entry.AbsenceDeduction,
                    entry.SalaryAdvance,
                    entry.OtherDeductions,
                    entry.NetPay
                }
            });
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(run);
    }

    public async Task<PayrollRunResponse?> ApproveRunAsync(
        int runId,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .Include(payrollRun => payrollRun.Entries)
            .Include(payrollRun => payrollRun.TaxBracketSnapshots)
            .FirstOrDefaultAsync(payrollRun => payrollRun.Id == runId, cancellationToken);
        if (run is null)
            return null;
        if (!string.Equals(run.Status, DraftStatus, StringComparison.Ordinal))
            throw new PayrollConflictException("Only draft payroll runs can be approved.");
        if (run.TaxBracketSnapshots.Count == 0 || run.TaxSettingsEffectiveAtUtc is null)
        {
            throw new PayrollTaxConfigurationException(
                "Tax brackets must be configured and snapshotted before payroll can be approved.");
        }
        if (run.Entries.Count == 0 ||
            run.Entries.Any(entry =>
                entry.GrossPay is null ||
                entry.IncomeTax is null ||
                entry.EmployeePension is null ||
                entry.EmployerPension is null ||
                entry.NetPay is null ||
                entry.NetPay < 0))
        {
            throw new PayrollValidationException(
                "Every employee must have a valid completed calculation before payroll can be approved.");
        }

        run.Status = ApprovedStatus;
        run.ApprovedAtUtc = DateTimeOffset.UtcNow;
        run.ApprovedByUserId = actor.UserId;
        run.ReturnComment = null;
        await WriteAuditAsync(
            actor,
            "PayrollRunApproved",
            "PayrollRun",
            run.Id.ToString(CultureInfo.InvariantCulture),
            new { run.Period, run.Status });
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(run);
    }

    public async Task<PayrollRunResponse?> ReturnRunAsync(
        int runId,
        ReturnPayrollRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .Include(payrollRun => payrollRun.Entries)
            .Include(payrollRun => payrollRun.TaxBracketSnapshots)
            .FirstOrDefaultAsync(payrollRun => payrollRun.Id == runId, cancellationToken);
        if (run is null)
            return null;
        if (!string.Equals(run.Status, DraftStatus, StringComparison.Ordinal))
            throw new PayrollConflictException("Only a draft payroll run can be returned to the Accountant.");

        run.ReturnComment = request.Comment.Trim();
        run.ReturnedAtUtc = DateTimeOffset.UtcNow;
        run.ReturnedByUserId = actor.UserId;
        await WriteAuditAsync(
            actor,
            "PayrollRunReturned",
            "PayrollRun",
            run.Id.ToString(CultureInfo.InvariantCulture),
            new { run.Period, Comment = run.ReturnComment });
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(run);
    }

    public async Task<PayrollRunResponse?> MarkRunPaidAsync(
        int runId,
        MarkPayrollPaidRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var run = await _db.PayrollRuns
            .Include(payrollRun => payrollRun.Entries)
            .Include(payrollRun => payrollRun.TaxBracketSnapshots)
            .FirstOrDefaultAsync(payrollRun => payrollRun.Id == runId, cancellationToken);
        if (run is null)
            return null;
        if (string.Equals(run.Status, PaidStatus, StringComparison.Ordinal))
            return ToResponse(run);
        if (!string.Equals(run.Status, ApprovedStatus, StringComparison.Ordinal))
            throw new PayrollConflictException("Only approved payroll runs can be marked paid.");
        if (request.PaidAtUtc == default || request.PaidAtUtc > DateTimeOffset.UtcNow.AddDays(1))
            throw new PayrollValidationException("The recorded payment date cannot be in the future.");

        run.Status = PaidStatus;
        run.PaidAtUtc = request.PaidAtUtc.ToUniversalTime();
        run.PaidBankReference = request.BankReference.Trim();
        await WriteAuditAsync(
            actor,
            "PayrollRunMarkedPaid",
            "PayrollRun",
            run.Id.ToString(CultureInfo.InvariantCulture),
            new
            {
                run.Period,
                run.PaidAtUtc,
                run.PaidBankReference,
                ExternalPaymentInitiated = false
            });
        await _db.SaveChangesAsync(cancellationToken);
        return ToResponse(run);
    }

    public async Task<IReadOnlyList<EmployeePayslipResponse>> GetMyPayslipsAsync(
        string staffId,
        CancellationToken cancellationToken)
    {
        var runs = await _db.PayrollRuns
            .AsNoTracking()
            .Where(run =>
                (run.Status == ApprovedStatus || run.Status == PaidStatus) &&
                run.Entries.Any(entry => entry.StaffId == staffId))
            .Include(run => run.Entries)
            .OrderByDescending(run => run.Period)
            .ToListAsync(cancellationToken);

        return runs.Select(run => new EmployeePayslipResponse(
                run.Period,
                run.Status,
                run.CreatedAtUtc,
                run.ApprovedAtUtc,
                run.PaidAtUtc,
                ToEntryResponse(run.Entries.Single(entry => entry.StaffId == staffId))))
            .ToList();
    }

    public async Task<PayrollSettingsResponse> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var taxRows = await _db.PayrollTaxBrackets
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var pensionRates = await _db.PayrollPensionRates
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var taxSets = taxRows
            .GroupBy(bracket => bracket.EffectiveAtUtc)
            .Select(group => new PayrollTaxBracketSetResponse(
                group.Key,
                group.OrderBy(bracket => bracket.LowerBound)
                    .Select(bracket => new PayrollTaxBracketResponse(
                        bracket.LowerBound,
                        bracket.UpperBound,
                        bracket.RatePercent))
                    .ToList()))
            .OrderByDescending(set => set.EffectiveAtUtc)
            .ToList();

        return new PayrollSettingsResponse(
            taxSets,
            pensionRates
                .OrderByDescending(rate => rate.EffectiveAtUtc)
                .Select(rate => new PayrollPensionRateResponse(
                    rate.Id,
                    rate.EffectiveAtUtc,
                    rate.EmployeeRatePercent,
                    rate.EmployerRatePercent))
                .ToList());
    }

    public async Task<PayrollSettingsResponse> SetTaxBracketsAsync(
        SetPayrollTaxBracketsRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var effectiveAtUtc = NormalizeEffectiveDate(request.EffectiveAtUtc);
        var requestedBrackets = PayrollCalculator.ValidateTaxBrackets(request.Brackets
            .Select(bracket => new PayrollTaxBracketRate(
                RoundMoney(bracket.LowerBound),
                bracket.UpperBound is null ? null : RoundMoney(bracket.UpperBound.Value),
                RoundRatePercent(bracket.RatePercent)))
            .ToList());
        var currentBrackets = (await _db.PayrollTaxBrackets
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken))
            .Where(bracket => bracket.EffectiveAtUtc == effectiveAtUtc)
            .ToList();

        foreach (var current in currentBrackets)
        {
            var replacement = requestedBrackets.FirstOrDefault(bracket =>
                bracket.LowerBound == current.LowerBound);
            if (replacement is null)
            {
                if (!current.IsDeleted)
                {
                    current.IsDeleted = true;
                    current.DeletedAtUtc = DateTime.UtcNow;
                }
                continue;
            }

            current.UpperBound = replacement.UpperBound;
            current.RatePercent = replacement.RatePercent;
            current.IsDeleted = false;
            current.DeletedAtUtc = null;
        }

        foreach (var bracket in requestedBrackets.Where(bracket =>
                     currentBrackets.All(current => current.LowerBound != bracket.LowerBound)))
        {
            _db.PayrollTaxBrackets.Add(new PayrollTaxBracket
            {
                EffectiveAtUtc = effectiveAtUtc,
                LowerBound = bracket.LowerBound,
                UpperBound = bracket.UpperBound,
                RatePercent = bracket.RatePercent
            });
        }

        await WriteAuditAsync(
            actor,
            "PayrollTaxBracketsUpdated",
            "PayrollTaxBrackets",
            effectiveAtUtc.ToString("O", CultureInfo.InvariantCulture),
            new { EffectiveAtUtc = effectiveAtUtc, Brackets = requestedBrackets });
        await _db.SaveChangesAsync(cancellationToken);
        return await GetSettingsAsync(cancellationToken);
    }

    public async Task<PayrollSettingsResponse> SetPensionRateAsync(
        SetPayrollPensionRateRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var effectiveAtUtc = NormalizeEffectiveDate(request.EffectiveAtUtc);
        var rate = (await _db.PayrollPensionRates
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken))
            .FirstOrDefault(item => item.EffectiveAtUtc == effectiveAtUtc);
        var isNewRate = rate is null;
        if (rate is null)
        {
            rate = new PayrollPensionRate { EffectiveAtUtc = effectiveAtUtc };
            _db.PayrollPensionRates.Add(rate);
        }

        var before = new { rate.EmployeeRatePercent, rate.EmployerRatePercent };
        rate.EmployeeRatePercent = RoundRatePercent(request.EmployeeRatePercent);
        rate.EmployerRatePercent = RoundRatePercent(request.EmployerRatePercent);
        rate.IsDeleted = false;
        rate.DeletedAtUtc = null;

        await WriteAuditAsync(
            actor,
            isNewRate ? "PayrollPensionRatesCreated" : "PayrollPensionRatesUpdated",
            "PayrollPensionRates",
            effectiveAtUtc.ToString("O", CultureInfo.InvariantCulture),
            new
            {
                Before = before,
                After = new { rate.EmployeeRatePercent, rate.EmployerRatePercent }
            });
        await _db.SaveChangesAsync(cancellationToken);
        return await GetSettingsAsync(cancellationToken);
    }

    private static void ValidateSalaryProfileRequest(
        SetPayrollSalaryRequest request,
        IReadOnlyList<SetPayrollRecurringDeductionRequest> deductions)
    {
        if (request.TaxableAllowance is null ||
            request.NonTaxableAllowance is null ||
            request.RecurringDeductionsRecorded is null ||
            request.IsPensionEligible is null)
        {
            throw new PayrollValidationException(
                "Taxable allowance, non-taxable allowance, recurring-deduction status, and pension eligibility must be recorded.");
        }

        if (request.ClearBankAccountNumber && !string.IsNullOrWhiteSpace(request.BankAccountNumber))
            throw new PayrollValidationException("Choose either to clear or replace the bank account number.");
        if (request.RecurringDeductionsRecorded == false && deductions.Count > 0)
            throw new PayrollValidationException(
                "Recurring deductions must be marked as recorded before amounts can be supplied.");
        if (deductions.Count > 100)
            throw new PayrollValidationException("A salary profile cannot contain more than 100 recurring deductions.");
        if (deductions
            .Select(deduction => deduction.Name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() != deductions.Count)
        {
            throw new PayrollValidationException("Recurring deduction names must be unique per employee.");
        }
    }

    private static DateTimeOffset GetPeriodStart(string period)
    {
        if (!DateTime.TryParseExact(
                $"{period}-01",
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            throw new PayrollValidationException("Payroll period must use the YYYY-MM format.");
        }

        return new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc));
    }

    private static DateTimeOffset NormalizeEffectiveDate(DateTimeOffset effectiveAtUtc)
    {
        if (effectiveAtUtc == default)
            throw new PayrollValidationException("A valid effective date is required.");
        return new DateTimeOffset(effectiveAtUtc.UtcDateTime.Date, TimeSpan.Zero);
    }

    private static void ApplyCalculation(
        PayrollEntry entry,
        IReadOnlyList<PayrollTaxBracketRate> taxBrackets,
        PayrollPensionRate pensionRate)
    {
        if (entry.TaxableAllowances is null ||
            entry.NonTaxableAllowances is null ||
            entry.RecurringDeductions is null ||
            entry.IsPensionEligible is null)
        {
            throw new PayrollValidationException(
                $"Payroll profile data is not recorded for {entry.EmployeeName}.");
        }

        PayrollCalculationResult result;
        try
        {
            result = PayrollCalculator.Calculate(new PayrollCalculationInput(
                entry.BaseSalary,
                entry.TaxableAllowances.Value,
                entry.NonTaxableAllowances.Value,
                entry.OvertimeAmount,
                entry.BonusAmount ?? 0m,
                entry.RecurringDeductions.Value,
                entry.AbsenceDeduction ?? 0m,
                entry.SalaryAdvance ?? 0m,
                entry.OtherDeductions ?? 0m,
                entry.IsPensionEligible.Value,
                pensionRate.EmployeeRatePercent,
                pensionRate.EmployerRatePercent,
                taxBrackets));
        }
        catch (PayrollCalculationException exception)
        {
            throw new PayrollValidationException(exception.Message);
        }

        entry.BaseSalary = RoundMoney(entry.BaseSalary);
        entry.OvertimeAmount = RoundMoney(entry.OvertimeAmount);
        entry.TaxableAllowances = RoundMoney(entry.TaxableAllowances.Value);
        entry.NonTaxableAllowances = RoundMoney(entry.NonTaxableAllowances.Value);
        entry.RecurringDeductions = result.RecurringDeductions;
        entry.BonusAmount = RoundMoney(entry.BonusAmount ?? 0m);
        entry.AbsenceDeduction = result.AbsenceDeduction;
        entry.SalaryAdvance = result.SalaryAdvance;
        entry.OtherDeductions = result.OtherDeductions;
        entry.DeductionsAmount = RoundMoney(
            result.RecurringDeductions +
            result.AbsenceDeduction +
            result.SalaryAdvance +
            result.OtherDeductions);
        entry.GrossPay = result.GrossPay;
        entry.TaxableIncome = result.TaxableIncome;
        entry.IncomeTax = result.IncomeTax;
        entry.EmployeePension = result.EmployeePension;
        entry.EmployerPension = result.EmployerPension;
        entry.NetPay = result.NetPay;
    }

    private Task WriteAuditAsync(
        PayrollActor actor,
        string action,
        string entityType,
        string entityId,
        object details)
    {
        _db.PayrollAuditLogs.Add(new PayrollAuditLog
        {
            ActorUserId = actor.UserId,
            ActorStaffId = actor.StaffId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Details = JsonSerializer.Serialize(details)
        });
        return Task.CompletedTask;
    }

    private static PayrollRunResponse ToResponse(PayrollRun run)
    {
        var entries = run.Entries
            .Where(entry => !entry.IsDeleted)
            .OrderBy(entry => entry.EmployeeName)
            .Select(ToEntryResponse)
            .ToList();

        return new PayrollRunResponse(
            run.Id,
            run.Period,
            run.Status,
            run.CreatedAtUtc,
            run.ApprovedAtUtc,
            run.PaidAtUtc,
            run.PaidBankReference,
            run.ReturnedAtUtc,
            run.ReturnComment,
            run.TaxSettingsEffectiveAtUtc,
            run.PensionSettingsEffectiveAtUtc,
            run.EmployeePensionRatePercent,
            run.EmployerPensionRatePercent,
            entries.Sum(entry => entry.BaseSalary),
            entries.Sum(entry => entry.OvertimeAmount),
            entries.Sum(entry => entry.DeductionsAmount),
            SumRecorded(entries.Select(entry => entry.GrossPay)),
            SumRecorded(entries.Select(entry => entry.IncomeTax)),
            SumRecorded(entries.Select(entry => entry.EmployeePension)),
            SumRecorded(entries.Select(entry => entry.EmployerPension)),
            entries.Sum(entry => entry.NetPay),
            entries);
    }

    private static PayrollEntryResponse ToEntryResponse(PayrollEntry entry) =>
        new(
            entry.Id,
            entry.StaffId,
            entry.EmployeeName,
            entry.Role,
            entry.Department,
            entry.EmploymentType,
            entry.BaseSalary,
            entry.OvertimeAmount,
            entry.DeductionsAmount,
            entry.NetPay ?? RoundMoney(entry.BaseSalary + entry.OvertimeAmount - entry.DeductionsAmount),
            entry.TaxableAllowances,
            entry.NonTaxableAllowances,
            entry.RecurringDeductions,
            entry.BonusAmount,
            entry.AbsenceDeduction,
            entry.SalaryAdvance,
            entry.OtherDeductions,
            entry.GrossPay,
            entry.TaxableIncome,
            entry.IncomeTax,
            entry.EmployeePension,
            entry.EmployerPension,
            entry.IsPensionEligible);

    private static decimal? SumRecorded(IEnumerable<decimal?> values)
    {
        var recordedValues = values.ToList();
        return recordedValues.Any(value => value is null)
            ? null
            : recordedValues.Sum(value => value!.Value);
    }

    private static string? NormalizeText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static decimal RoundMoney(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static decimal RoundRatePercent(decimal ratePercent) =>
        decimal.Round(ratePercent, 3, MidpointRounding.AwayFromZero);

    private sealed record EmployeeIdentity(
        string StaffId,
        string FullName,
        string Role,
        string? Department,
        string? EmploymentType,
        bool IsActive);
}
