using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("payroll")]
[Authorize(Roles = "accountant")]
public sealed class PayrollController : ControllerBase
{
    private static readonly System.Text.RegularExpressions.Regex PeriodPattern = new(
        @"^\d{4}-(0[1-9]|1[0-2])$",
        System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private readonly IPayrollService _payrollService;

    public PayrollController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    /// <summary>Returns active and inactive employee payroll profiles.</summary>
    [HttpGet("employees")]
    [ProducesResponseType(typeof(IReadOnlyList<PayrollEmployeeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PayrollEmployeeResponse>>> GetEmployees(
        CancellationToken cancellationToken)
    {
        return Ok(await _payrollService.GetEmployeesAsync(cancellationToken));
    }

    /// <summary>Creates or updates salary components and encrypted bank details.</summary>
    [HttpPut("employees/{staffId}/salary")]
    [ProducesResponseType(typeof(PayrollEmployeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollEmployeeResponse>> SetSalary(
        string staffId,
        [FromBody] SetPayrollSalaryRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var employee = await _payrollService.SetSalaryAsync(
                staffId,
                request,
                actor,
                cancellationToken);
            return employee is null ? NotFound() : Ok(employee);
        }
        catch (PayrollValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = exception.Message });
        }
    }

    /// <summary>Returns a payroll run for a calendar month, if one exists.</summary>
    [HttpGet("runs")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollRunResponse>> GetRun(
        [FromQuery] string period,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(period) || !PeriodPattern.IsMatch(period))
            return BadRequest(new { message = "Period must use the YYYY-MM format." });

        var run = await _payrollService.GetRunAsync(period, cancellationToken);
        return run is null ? NotFound() : Ok(run);
    }

    /// <summary>Creates a draft run for all active employees with complete profiles.</summary>
    [HttpPost("runs")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunResponse>> CreateRun(
        [FromBody] CreatePayrollRunRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var run = await _payrollService.CreateRunAsync(request, actor, cancellationToken);
            return CreatedAtAction(nameof(GetRun), new { period = run.Period }, run);
        }
        catch (PayrollTaxConfigurationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollConflictException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    /// <summary>Updates draft-only overtime, bonus, absence, advance, and other deductions.</summary>
    [HttpPut("runs/{runId:int}/entries/{entryId:int}")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunResponse>> UpdateEntry(
        int runId,
        int entryId,
        [FromBody] UpdatePayrollEntryRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var run = await _payrollService.UpdateEntryAsync(
                runId,
                entryId,
                request,
                actor,
                cancellationToken);
            return run is null ? NotFound() : Ok(run);
        }
        catch (PayrollTaxConfigurationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollCalculationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollConflictException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    /// <summary>Records when an approved payroll was paid externally; no transfer is initiated.</summary>
    [HttpPost("runs/{runId:int}/mark-paid")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunResponse>> MarkRunPaid(
        int runId,
        [FromBody] MarkPayrollPaidRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var run = await _payrollService.MarkRunPaidAsync(
                runId,
                request,
                actor,
                cancellationToken);
            return run is null ? NotFound() : Ok(run);
        }
        catch (PayrollValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollConflictException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    private PayrollActor? GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var staffId = User.FindFirstValue("staffId");
        return int.TryParse(userId, out var parsedUserId) && !string.IsNullOrWhiteSpace(staffId)
            ? new PayrollActor(parsedUserId, staffId)
            : null;
    }
}
