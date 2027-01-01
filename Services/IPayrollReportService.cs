using SchoolBackend.Dtos;

namespace SchoolBackend.Services;

public interface IPayrollReportService
{
    Task<PayrollMonthlyReportResponse?> GetMonthlyReportAsync(
        int runId,
        CancellationToken cancellationToken);

    Task<PayrollTaxReportResponse?> GetTaxReportAsync(
        int runId,
        CancellationToken cancellationToken);

    Task<PayrollPensionReportResponse?> GetPensionReportAsync(
        int runId,
        CancellationToken cancellationToken);

    Task<byte[]?> ExportBankTransferListAsync(
        int runId,
        PayrollActor actor,
        CancellationToken cancellationToken);
}
