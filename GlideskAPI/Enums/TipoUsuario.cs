namespace GlideskAPI.Enums;

/// <summary>Perfil do usuário. Persistido como INT na coluna Usuarios.TipoUsuario.</summary>
public enum TipoUsuario
{
    Usuario = 1,
    Atendente = 2,
    Supervisor = 3,
    Admin = 4
}
