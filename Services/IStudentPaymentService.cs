using SchoolBackend.Dtos;

namespace SchoolBackend.Services;

public interface IStudentPaymentService
{
    Task<IReadOnlyList<StudentPaymentResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentPaymentResponse>> GetHistoryAsync(
        int studentDbId,
        CancellationToken cancellationToken);
    Task<StudentPaymentResponse?> GetByIdAsync(
        int studentDbId,
        int paymentId,
        CancellationToken cancellationToken);
    Task<StudentPaymentResponse?> CreateAsync(
        int studentDbId,
        CreateStudentPaymentRequest request,
        CancellationToken cancellationToken);
}
