namespace TallerAutomotriz.Datos.Constants;

/// <summary>
/// Nombres constantes de los roles soportados en el sistema del taller automotriz.
/// </summary>
public static class RoleNames
{
    public const string Cliente = "Cliente";
    public const string Administrador = "Administrador";

    public static readonly IReadOnlyList<string> All = [Cliente, Administrador];
}
