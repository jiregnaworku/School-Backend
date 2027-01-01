using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("accountant")]
[Authorize(Roles = "accountant")]
public sealed class AccountantLedgerController : ControllerBase
{
    private readonly IAccountantLedgerService _ledgerService;

    public AccountantLedgerController(IAccountantLedgerService ledgerService)
    {
        _ledgerService = ledgerService;
    }

    /// <summary>Returns recorded school expense payments.</summary>
    [HttpGet("expenses")]
    [ProducesResponseType(typeof(IReadOnlyList<ExpenseResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ExpenseResponse>>> GetExpenses(
        CancellationToken cancellationToken)
    {
        return Ok(await _ledgerService.GetExpensesAsync(cancellationToken));
    }

    /// <summary>Records a school expense payment and deducts petty cash when selected.</summary>
    [HttpPost("expenses")]
    [ProducesResponseType(typeof(ExpenseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ExpenseResponse>> CreateExpense(
        [FromBody] CreateExpenseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var expense = await _ledgerService.CreateExpenseAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetExpenses), expense);
        }
        catch (AccountantLedgerValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    /// <summary>Returns the current petty-cash balance and its funding and spending history.</summary>
    [HttpGet("petty-cash")]
    [ProducesResponseType(typeof(PettyCashSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PettyCashSummaryResponse>> GetPettyCash(
        CancellationToken cancellationToken)
    {
        return Ok(await _ledgerService.GetPettyCashAsync(cancellationToken));
    }

    /// <summary>Adds funds to petty cash and records the funding source.</summary>
    [HttpPost("petty-cash/funding")]
    [ProducesResponseType(typeof(PettyCashSummaryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PettyCashSummaryResponse>> AddPettyCashFunding(
        [FromBody] AddPettyCashFundingRequest request,
        CancellationToken cancellationToken)
    {
        var summary = await _ledgerService.AddPettyCashFundingAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetPettyCash), summary);
    }
}
