using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolBackend.Dtos;
using SchoolBackend.Services;

namespace SchoolBackend.Controllers;

[ApiController]
[Route("students/{studentDbId:int}/payments")]
[Authorize(Roles = "accountant")]
public sealed class StudentPaymentsController : ControllerBase
{
    private readonly IStudentPaymentService _studentPaymentService;

    public StudentPaymentsController(IStudentPaymentService studentPaymentService)
    {
        _studentPaymentService = studentPaymentService;
    }

    /// <summary>Returns recorded payments for all students.</summary>
    [HttpGet("/payments")]
    [ProducesResponseType(typeof(IReadOnlyList<StudentPaymentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentPaymentResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await _studentPaymentService.GetAllAsync(cancellationToken));
    }

    /// <summary>Returns payment history for a student.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StudentPaymentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentPaymentResponse>>> GetHistory(
        int studentDbId,
        CancellationToken cancellationToken)
    {
        return Ok(await _studentPaymentService.GetHistoryAsync(studentDbId, cancellationToken));
    }

    /// <summary>Returns a single student payment receipt.</summary>
    [HttpGet("{paymentId:int}")]
    [ProducesResponseType(typeof(StudentPaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentPaymentResponse>> GetById(
        int studentDbId,
        int paymentId,
        CancellationToken cancellationToken)
    {
        var payment = await _studentPaymentService.GetByIdAsync(
            studentDbId,
            paymentId,
            cancellationToken);
        return payment is null ? NotFound() : Ok(payment);
    }

    /// <summary>Records a payment and creates its receipt.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(StudentPaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentPaymentResponse>> Create(
        int studentDbId,
        [FromBody] CreateStudentPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var payment = await _studentPaymentService.CreateAsync(
            studentDbId,
            request,
            cancellationToken);
        return payment is null
            ? NotFound()
            : CreatedAtAction(
                nameof(GetById),
                new { studentDbId, paymentId = payment.Id },
                payment);
    }
}
