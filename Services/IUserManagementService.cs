using SchoolBackend.Dtos;

namespace SchoolBackend.Services;

public interface IUserManagementService
{
    Task<IReadOnlyList<AdminUserResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<AdminUserResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<AdminUserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<AdminUserResponse?> UpdateAsync(
        int id,
        UpdateUserRequest request,
        int actingUserId,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken);
}
