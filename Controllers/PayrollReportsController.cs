using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("payroll/reports")]
[Authorize(Roles = "accountant,director")]
public sealed class PayrollReportsController : ControllerBase
{
    private readonly IPayrollReportService _payrollReportService;

    public PayrollReportsController(IPayrollReportService payrollReportService)
    {
        _payrollReportService = payrollReportService;
    }

    /// <summary>Returns the monthly payroll summary for a saved run.</summary>
    [HttpGet("{runId:int}/monthly")]
    [ProducesResponseType(typeof(PayrollMonthlyReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollMonthlyReportResponse>> GetMonthlyReport(
        int runId,
        CancellationToken cancellationToken)
    {
        var report = await _payrollReportService.GetMonthlyReportAsync(runId, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    /// <summary>Returns the employee-level income-tax report for a saved run.</summary>
    [HttpGet("{runId:int}/tax")]
    [ProducesResponseType(typeof(PayrollTaxReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollTaxReportResponse>> GetTaxReport(
        int runId,
        CancellationToken cancellationToken)
    {
        var report = await _payrollReportService.GetTaxReportAsync(runId, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    /// <summary>Returns the employee-level pension report for a saved run.</summary>
    [HttpGet("{runId:int}/pension")]
    [ProducesResponseType(typeof(PayrollPensionReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollPensionReportResponse>> GetPensionReport(
        int runId,
        CancellationToken cancellationToken)
    {
        var report = await _payrollReportService.GetPensionReportAsync(runId, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    /// <summary>Exports the approved payroll's bank transfer list to Excel; no transfer is initiated.</summary>
    [HttpGet("{runId:int}/bank-transfers.xlsx")]
    [Authorize(Roles = "accountant")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ExportBankTransferList(
        int runId,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            var workbook = await _payrollReportService.ExportBankTransferListAsync(
                runId,
                actor,
                cancellationToken);
            return workbook is null
                ? NotFound()
                : File(
                    workbook,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"payroll-bank-transfers-{runId}.xlsx");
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
