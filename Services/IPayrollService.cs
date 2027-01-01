using SchoolBackend.Dtos;

namespace SchoolBackend.Services;

public interface IPayrollService
{
    Task<IReadOnlyList<PayrollEmployeeResponse>> GetEmployeesAsync(CancellationToken cancellationToken);
    Task<PayrollEmployeeResponse?> SetSalaryAsync(
        string staffId,
        SetPayrollSalaryRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<PayrollRunResponse?> GetRunAsync(string period, CancellationToken cancellationToken);
    Task<PayrollRunResponse?> GetDirectorRunAsync(int runId, CancellationToken cancellationToken);
    Task<IReadOnlyList<PayrollRunSummaryResponse>> GetDirectorRunsAsync(CancellationToken cancellationToken);
    Task<PayrollRunResponse> CreateRunAsync(
        CreatePayrollRunRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<PayrollRunResponse?> UpdateEntryAsync(
        int runId,
        int entryId,
        UpdatePayrollEntryRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<PayrollRunResponse?> ApproveRunAsync(
        int runId,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<PayrollRunResponse?> ReturnRunAsync(
        int runId,
        ReturnPayrollRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<PayrollRunResponse?> MarkRunPaidAsync(
        int runId,
        MarkPayrollPaidRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeePayslipResponse>> GetMyPayslipsAsync(
        string staffId,
        CancellationToken cancellationToken);
    Task<PayrollSettingsResponse> GetSettingsAsync(CancellationToken cancellationToken);
    Task<PayrollSettingsResponse> SetTaxBracketsAsync(
        SetPayrollTaxBracketsRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
    Task<PayrollSettingsResponse> SetPensionRateAsync(
        SetPayrollPensionRateRequest request,
        PayrollActor actor,
        CancellationToken cancellationToken);
}
