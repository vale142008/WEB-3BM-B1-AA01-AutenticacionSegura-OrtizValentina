using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TallerAutomotriz.Datos.Constants;
using TallerAutomotriz.Datos.Entities;
using TallerAutomotriz.Negocio.DTOs;
using TallerAutomotriz.Negocio.Interfaces;

namespace TallerAutomotriz.Negocio.Services;

/// <summary>
/// Servicio administrativo para listar usuarios, cambiar roles y habilitar o deshabilitar cuentas.
/// Protege la integridad evitando deshabilitar o degradar al último administrador activo.
/// </summary>
public class UserAdminService : IUserAdminService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<UserAdminService> _logger;

    public UserAdminService(
        UserManager<ApplicationUser> userManager,
        ILogger<UserAdminService> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AdminUserListItemDto>> ListUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .OrderByDescending(u => u.FechaRegistroUtc)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var result = new List<AdminUserListItemDto>(users.Count);

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var primaryRole = roles.FirstOrDefault() ?? RoleNames.Cliente;
            var isLockedOut = user.LockoutEnabled && user.LockoutEnd.HasValue && user.LockoutEnd.Value > now;

            result.Add(new AdminUserListItemDto(
                user.Id,
                user.NombreCompleto,
                user.Email ?? string.Empty,
                primaryRole,
                user.IsActive,
                isLockedOut,
                user.LockoutEnd,
                user.FechaRegistroUtc));
        }

        return result;
    }

    public async Task<AdminDashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var users = await ListUsersAsync(cancellationToken);
        return new AdminDashboardSummaryDto(
            TotalUsuarios: users.Count,
            UsuariosActivos: users.Count(u => u.IsActive),
            TotalAdministradores: users.Count(u => u.RolActual == RoleNames.Administrador),
            TotalClientes: users.Count(u => u.RolActual == RoleNames.Cliente),
            CuentasBloqueadas: users.Count(u => u.IsLockedOut));
    }

    public async Task<ServiceResult> UpdateUserRoleAsync(
        string targetUserId,
        string newRole,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!RoleNames.All.Contains(newRole))
        {
            return ServiceResult.Fail("El rol seleccionado no es válido.");
        }

        var targetUser = await _userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            return ServiceResult.Fail("El usuario seleccionado no existe.");
        }

        var currentRoles = await _userManager.GetRolesAsync(targetUser);
        if (currentRoles.Count == 1 && currentRoles[0] == newRole)
        {
            return ServiceResult.Ok($"El usuario ya tiene asignado el rol {newRole}.");
        }

        var isCurrentlyAdmin = currentRoles.Contains(RoleNames.Administrador);
        if (isCurrentlyAdmin && newRole != RoleNames.Administrador)
        {
            if (targetUser.Id == actingAdminId)
            {
                return ServiceResult.Fail("No puedes quitarte a ti mismo el rol de Administrador.");
            }

            if (targetUser.IsActive && await CountActiveAdminsAsync() <= 1)
            {
                return ServiceResult.Fail("Operación rechazada: no se puede quitar privilegios al último administrador activo.");
            }
        }

        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(targetUser, currentRoles);
            if (!removeResult.Succeeded)
            {
                return ServiceResult.Fail(removeResult.Errors.Select(e => e.Description));
            }
        }

        var addResult = await _userManager.AddToRoleAsync(targetUser, newRole);
        if (!addResult.Succeeded)
        {
            return ServiceResult.Fail(addResult.Errors.Select(e => e.Description));
        }

        // Rota el SecurityStamp para que el cambio de permisos se refleje en sesiones activas.
        await _userManager.UpdateSecurityStampAsync(targetUser);
        _logger.LogInformation(
            "Administrador {AdminId} cambió el rol de {TargetUserId} a {NewRole}.",
            actingAdminId,
            targetUser.Id,
            newRole);

        return ServiceResult.Ok($"Rol de {targetUser.Email} actualizado a {newRole}.");
    }

    public async Task<ServiceResult> SetUserActiveStatusAsync(
        string targetUserId,
        bool isActive,
        string actingAdminId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var targetUser = await _userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            return ServiceResult.Fail("El usuario seleccionado no existe.");
        }

        if (!isActive && targetUser.Id == actingAdminId)
        {
            return ServiceResult.Fail("No puedes deshabilitar tu propia cuenta de administrador.");
        }

        if (!isActive && targetUser.IsActive)
        {
            var roles = await _userManager.GetRolesAsync(targetUser);
            if (roles.Contains(RoleNames.Administrador) && await CountActiveAdminsAsync() <= 1)
            {
                return ServiceResult.Fail("Operación rechazada: no se puede deshabilitar al último administrador activo.");
            }
        }

        targetUser.IsActive = isActive;
        if (!isActive)
        {
            targetUser.LockoutEnd = DateTimeOffset.MaxValue;
        }
        else
        {
            targetUser.LockoutEnd = null;
            targetUser.AccessFailedCount = 0;
        }

        var updateResult = await _userManager.UpdateAsync(targetUser);
        if (!updateResult.Succeeded)
        {
            return ServiceResult.Fail(updateResult.Errors.Select(e => e.Description));
        }

        await _userManager.UpdateSecurityStampAsync(targetUser);
        _logger.LogInformation(
            "Administrador {AdminId} cambió el estado de {TargetUserId} a Activo={IsActive}.",
            actingAdminId,
            targetUser.Id,
            isActive);

        var stateLabel = isActive ? "habilitada" : "deshabilitada";
        return ServiceResult.Ok($"La cuenta {targetUser.Email} fue {stateLabel} correctamente.");
    }

    private async Task<int> CountActiveAdminsAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync(RoleNames.Administrador);
        return admins.Count(a => a.IsActive);
    }
}
