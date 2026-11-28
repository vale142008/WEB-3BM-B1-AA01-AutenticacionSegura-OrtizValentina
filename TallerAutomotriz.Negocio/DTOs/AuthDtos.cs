namespace TallerAutomotriz.Negocio.DTOs;

/// <summary>
/// Resultado estándar de operaciones en la capa de negocio.
/// </summary>
public class ServiceResult
{
    public bool Succeeded { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    public static ServiceResult Ok(string? message = null) =>
        new() { Succeeded = true, Message = message };

    public static ServiceResult Fail(params string[] errors) =>
        new() { Succeeded = false, Errors = errors.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray() };

    public static ServiceResult Fail(IEnumerable<string> errors) =>
        new() { Succeeded = false, Errors = errors.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray() };
}

public record RegisterRequest(string NombreCompleto, string Email, string Password);

public record LoginRequest(string Email, string Password, bool RememberMe);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

public record ChangePasswordRequest(string UserId, string CurrentPassword, string NewPassword);

public record UserProfileDto(
    string Id,
    string NombreCompleto,
    string Email,
    IReadOnlyList<string> Roles,
    bool IsActive,
    DateTime FechaRegistroUtc);

public record AdminUserListItemDto(
    string Id,
    string NombreCompleto,
    string Email,
    string RolActual,
    bool IsActive,
    bool IsLockedOut,
    DateTimeOffset? LockoutEnd,
    DateTime FechaRegistroUtc);

public record AdminDashboardSummaryDto(
    int TotalUsuarios,
    int UsuariosActivos,
    int TotalAdministradores,
    int TotalClientes,
    int CuentasBloqueadas);
