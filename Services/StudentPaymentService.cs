using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Services;

public sealed class StudentPaymentService : IStudentPaymentService
{
    private readonly AppDbContext _db;

    public StudentPaymentService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<StudentPaymentResponse>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await _db.StudentPayments
            .AsNoTracking()
            .OrderByDescending(payment => payment.PaidAtUtc)
            .ThenByDescending(payment => payment.Id)
            .Select(payment => new StudentPaymentResponse(
                payment.Id,
                payment.StudentDbId,
                payment.Student!.StudentId,
                payment.Student!.FullName,
                payment.Student!.AcademicYear,
                payment.Student!.Branch,
                payment.Student!.Grade,
                payment.Student!.Section,
                payment.ReceiptNumber,
                payment.Amount,
                payment.MonthsCovered,
                payment.PaymentMethod,
                payment.Reference,
                payment.PaidAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentPaymentResponse>> GetHistoryAsync(
        int studentDbId,
        CancellationToken cancellationToken)
    {
        return await _db.StudentPayments
            .AsNoTracking()
            .Where(payment => payment.StudentDbId == studentDbId)
            .OrderByDescending(payment => payment.PaidAtUtc)
            .ThenByDescending(payment => payment.Id)
            .Select(payment => new StudentPaymentResponse(
                payment.Id,
                payment.StudentDbId,
                payment.Student!.StudentId,
                payment.Student!.FullName,
                payment.Student!.AcademicYear,
                payment.Student!.Branch,
                payment.Student!.Grade,
                payment.Student!.Section,
                payment.ReceiptNumber,
                payment.Amount,
                payment.MonthsCovered,
                payment.PaymentMethod,
                payment.Reference,
                payment.PaidAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentPaymentResponse?> GetByIdAsync(
        int studentDbId,
        int paymentId,
        CancellationToken cancellationToken)
    {
        return await _db.StudentPayments
            .AsNoTracking()
            .Where(payment => payment.StudentDbId == studentDbId && payment.Id == paymentId)
            .Select(payment => new StudentPaymentResponse(
                payment.Id,
                payment.StudentDbId,
                payment.Student!.StudentId,
                payment.Student!.FullName,
                payment.Student!.AcademicYear,
                payment.Student!.Branch,
                payment.Student!.Grade,
                payment.Student!.Section,
                payment.ReceiptNumber,
                payment.Amount,
                payment.MonthsCovered,
                payment.PaymentMethod,
                payment.Reference,
                payment.PaidAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<StudentPaymentResponse?> CreateAsync(
        int studentDbId,
        CreateStudentPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var student = await _db.Students
            .FirstOrDefaultAsync(student => student.Id == studentDbId, cancellationToken);
        if (student is null)
            return null;

        var paidAtUtc = DateTimeOffset.UtcNow;
        var payment = new StudentPayment
        {
            StudentDbId = student.Id,
            ReceiptNumber = $"YAM-{paidAtUtc:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}",
            Amount = request.Amount,
            MonthsCovered = request.MonthsCovered,
            PaymentMethod = request.PaymentMethod,
            Reference = string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim(),
            PaidAtUtc = paidAtUtc,
            RecordedAtUtc = paidAtUtc
        };

        student.PaymentStatus = "Paid";
        student.UpdatedAt = DateTime.UtcNow;
        _db.StudentPayments.Add(payment);
        await _db.SaveChangesAsync(cancellationToken);

        return new StudentPaymentResponse(
            payment.Id,
            student.Id,
            student.StudentId,
            student.FullName,
            student.AcademicYear,
            student.Branch,
            student.Grade,
            student.Section,
            payment.ReceiptNumber,
            payment.Amount,
            payment.MonthsCovered,
            payment.PaymentMethod,
            payment.Reference,
            payment.PaidAtUtc);
    }
}
