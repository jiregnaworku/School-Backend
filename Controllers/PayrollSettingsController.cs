using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("payroll/settings")]
[Authorize(Roles = "accountant,director")]
public sealed class PayrollSettingsController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public PayrollSettingsController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    /// <summary>Returns effective-dated tax brackets and pension rates.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PayrollSettingsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PayrollSettingsResponse>> GetSettings(
        CancellationToken cancellationToken)
    {
        return Ok(await _payrollService.GetSettingsAsync(cancellationToken));
    }

    /// <summary>Saves an effective-dated progressive tax bracket set.</summary>
    [HttpPut("tax-brackets")]
    [Authorize(Roles = "accountant")]
    [ProducesResponseType(typeof(PayrollSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PayrollSettingsResponse>> SetTaxBrackets(
        [FromBody] SetPayrollTaxBracketsRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            return Ok(await _payrollService.SetTaxBracketsAsync(request, actor, cancellationToken));
        }
        catch (PayrollTaxConfigurationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (PayrollValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    /// <summary>Saves effective-dated employee and employer pension rates.</summary>
    [HttpPut("pension-rates")]
    [Authorize(Roles = "accountant")]
    [ProducesResponseType(typeof(PayrollSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PayrollSettingsResponse>> SetPensionRate(
        [FromBody] SetPayrollPensionRateRequest request,
        CancellationToken cancellationToken)
    {
        var actor = GetActor();
        if (actor is null)
            return Unauthorized();
        try
        {
            return Ok(await _payrollService.SetPensionRateAsync(request, actor, cancellationToken));
        }
        catch (PayrollValidationException exception)
        {
            return BadRequest(new { message = exception.Message });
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
