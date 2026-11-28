using TallerAutomotriz.Negocio.DTOs;

namespace TallerAutomotriz.Negocio.Interfaces;

public interface IAuthService
{
    Task<ServiceResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync();
    Task<ServiceResult> RequestPasswordResetAsync(
        string email,
        Func<string, string, string> buildResetLink,
        CancellationToken cancellationToken = default);
    Task<ServiceResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}

public interface IProfileService
{
    Task<UserProfileDto?> GetProfileAsync(string userId, CancellationToken cancellationToken = default);
    Task<ServiceResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
}

public interface IUserAdminService
{
    Task<IReadOnlyList<AdminUserListItemDto>> ListUsersAsync(CancellationToken cancellationToken = default);
    Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult> UpdateUserRoleAsync(
        string targetUserId,
        string newRole,
        string actingAdminId,
        CancellationToken cancellationToken = default);
    Task<ServiceResult> SetUserActiveStatusAsync(
        string targetUserId,
        bool isActive,
        string actingAdminId,
        CancellationToken cancellationToken = default);
}
