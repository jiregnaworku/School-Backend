using SchoolBackend.Dtos;

namespace SchoolBackend.Services;

public interface IAccountantLedgerService
{
    Task<IReadOnlyList<ExpenseResponse>> GetExpensesAsync(CancellationToken cancellationToken);

    Task<ExpenseResponse> CreateExpenseAsync(
        CreateExpenseRequest request,
        CancellationToken cancellationToken);

    Task<PettyCashSummaryResponse> GetPettyCashAsync(CancellationToken cancellationToken);

    Task<PettyCashSummaryResponse> AddPettyCashFundingAsync(
        AddPettyCashFundingRequest request,
        CancellationToken cancellationToken);
}
