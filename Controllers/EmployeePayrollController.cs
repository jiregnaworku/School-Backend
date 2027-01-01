using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("payroll/my-payslips")]
[Authorize(Roles = "admin,director,registrar,teacher,accountant")]
public sealed class EmployeePayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;

    public EmployeePayrollController(IPayrollService payrollService)
    {
        _payrollService = payrollService;
    }

    /// <summary>Returns only payslips belonging to the signed-in staff member.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeePayslipResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<EmployeePayslipResponse>>> GetMyPayslips(
        CancellationToken cancellationToken)
    {
        var staffId = User.FindFirstValue("staffId");
        if (string.IsNullOrWhiteSpace(staffId))
            return Unauthorized();

        return Ok(await _payrollService.GetMyPayslipsAsync(staffId, cancellationToken));
    }
}
