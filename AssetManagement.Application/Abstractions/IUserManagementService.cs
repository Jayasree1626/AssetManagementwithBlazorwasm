using AssetManagement.Contracts.Users;

namespace AssetManagement.Application.Abstractions;

public interface IUserManagementService
{
    Task<IReadOnlyList<UserResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserResponse> UpdateRolesAsync(
        string userId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssignableUserResponse>>
    GetAssignableUsersAsync(
        CancellationToken cancellationToken = default);
}