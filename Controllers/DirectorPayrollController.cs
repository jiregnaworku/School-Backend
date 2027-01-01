using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("payroll/director")]
[Authorize(Roles = "director")]
public sealed class DirectorPayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public DirectorPayrollController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    /// <summary>Lists monthly payroll runs for Director review.</summary>
    [HttpGet("runs")]
    [ProducesResponseType(typeof(IReadOnlyList<PayrollRunSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PayrollRunSummaryResponse>>> GetRuns(
        CancellationToken cancellationToken)
    {
        return Ok(await _payrollService.GetDirectorRunsAsync(cancellationToken));
    }

    /// <summary>Returns a complete payroll run for Director review.</summary>
    [HttpGet("runs/{runId:int}")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollRunResponse>> GetRun(
        int runId,
        CancellationToken cancellationToken)
    {
        var run = await _payrollService.GetDirectorRunAsync(runId, cancellationToken);
        return run is null ? NotFound() : Ok(run);
    }

    /// <summary>Approves and locks a calculated payroll draft.</summary>
    [HttpPost("runs/{runId:int}/approve")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunResponse>> ApproveRun(
        int runId,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var run = await _payrollService.ApproveRunAsync(runId, actor, cancellationToken);
            return run is null ? NotFound() : Ok(run);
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

    /// <summary>Returns a draft to the Accountant with a Director comment.</summary>
    [HttpPost("runs/{runId:int}/return")]
    [ProducesResponseType(typeof(PayrollRunResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PayrollRunResponse>> ReturnRun(
        int runId,
        [FromBody] ReturnPayrollRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var run = await _payrollService.ReturnRunAsync(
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
