using System.Data;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Services;

public sealed class AccountantLedgerService : IAccountantLedgerService
{
    private const string ExpenseType = "Expense";
    private const string PettyCashFundingType = "PettyCashFunding";
    private const string PettyCashPaymentMethod = "Petty Cash";

    private readonly AppDbContext _db;

    public AccountantLedgerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ExpenseResponse>> GetExpensesAsync(
        CancellationToken cancellationToken)
    {
        return await _db.AccountantLedgerEntries
            .AsNoTracking()
            .Where(entry => entry.Type == ExpenseType)
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new ExpenseResponse(
                entry.Id,
                entry.Category,
                entry.Description,
                entry.Amount,
                entry.PaymentMethod,
                entry.Reference,
                entry.OccurredAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<ExpenseResponse> CreateExpenseAsync(
        CreateExpenseRequest request,
        CancellationToken cancellationToken)
    {
        if (request.PaymentMethod == PettyCashPaymentMethod)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            var balance = await GetPettyCashBalanceAsync(cancellationToken);
            if (request.Amount > balance)
            {
                throw new AccountantLedgerValidationException(
                    $"Petty cash balance is {balance:0.00}; the expense amount is higher than the available balance.");
            }

            var pettyCashExpense = CreateExpenseEntry(request);
            _db.AccountantLedgerEntries.Add(pettyCashExpense);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ToExpenseResponse(pettyCashExpense);
        }

        var expense = CreateExpenseEntry(request);
        _db.AccountantLedgerEntries.Add(expense);
        await _db.SaveChangesAsync(cancellationToken);
        return ToExpenseResponse(expense);
    }

    public async Task<PettyCashSummaryResponse> GetPettyCashAsync(
        CancellationToken cancellationToken)
    {
        var transactions = await _db.AccountantLedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.Type == PettyCashFundingType ||
                (entry.Type == ExpenseType && entry.PaymentMethod == PettyCashPaymentMethod))
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new PettyCashTransactionResponse(
                entry.Id,
                entry.Type,
                entry.Description,
                entry.Amount,
                entry.PaymentMethod,
                entry.Reference,
                entry.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        var balance = transactions.Sum(transaction =>
            transaction.Type == PettyCashFundingType
                ? transaction.Amount
                : -transaction.Amount);

        return new PettyCashSummaryResponse(balance, transactions);
    }

    public async Task<PettyCashSummaryResponse> AddPettyCashFundingAsync(
        AddPettyCashFundingRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new AccountantLedgerEntry
        {
            Type = PettyCashFundingType,
            Category = "Petty Cash",
            Description = request.Description.Trim(),
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Reference = NormalizeReference(request.Reference),
            OccurredAtUtc = now
        };

        _db.AccountantLedgerEntries.Add(entry);
        await _db.SaveChangesAsync(cancellationToken);
        return await GetPettyCashAsync(cancellationToken);
    }

    private async Task<decimal> GetPettyCashBalanceAsync(CancellationToken cancellationToken)
    {
        var transactions = await _db.AccountantLedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.Type == PettyCashFundingType ||
                (entry.Type == ExpenseType && entry.PaymentMethod == PettyCashPaymentMethod))
            .Select(entry => new { entry.Type, entry.Amount })
            .ToListAsync(cancellationToken);

        return transactions.Sum(transaction =>
            transaction.Type == PettyCashFundingType
                ? transaction.Amount
                : -transaction.Amount);
    }

    private static AccountantLedgerEntry CreateExpenseEntry(CreateExpenseRequest request)
    {
        return new AccountantLedgerEntry
        {
            Type = ExpenseType,
            Category = request.Category,
            Description = request.Description.Trim(),
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            Reference = NormalizeReference(request.Reference),
            OccurredAtUtc = DateTimeOffset.UtcNow
        };
    }

    private static ExpenseResponse ToExpenseResponse(AccountantLedgerEntry entry)
    {
        return new ExpenseResponse(
            entry.Id,
            entry.Category,
            entry.Description,
            entry.Amount,
            entry.PaymentMethod,
            entry.Reference,
            entry.OccurredAtUtc);
    }

    private static string? NormalizeReference(string? reference) =>
        string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
}
