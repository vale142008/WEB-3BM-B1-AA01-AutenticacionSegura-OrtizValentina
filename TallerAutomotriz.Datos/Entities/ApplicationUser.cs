using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TallerAutomotriz.Datos.Entities;

/// <summary>
/// Entidad de usuario del módulo de identidad para el sistema de mantenimiento automotriz.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(120)]
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>
    /// Indica si la cuenta está habilitada para iniciar sesión.
    /// </summary>
    public bool IsActive { get; set; } = true;

    public DateTime FechaRegistroUtc { get; set; } = DateTime.UtcNow;
}
