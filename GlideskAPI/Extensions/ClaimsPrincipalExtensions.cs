using System.Security.Claims;
using GlideskAPI.Enums;
using GlideskAPI.Exceptions;

namespace GlideskAPI.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>ID do usuário autenticado, lido do claim "sub" (mapeado para NameIdentifier).</summary>
    public static int GetUsuarioId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedException("Token sem identificação de usuário.");

    /// <summary>Atendentes, supervisores e administradores podem ver e alterar chamados de outros usuários.</summary>
    public static bool IsEquipeAtendimento(this ClaimsPrincipal user) =>
        user.IsInRole(nameof(TipoUsuario.Atendente)) ||
        user.IsInRole(nameof(TipoUsuario.Supervisor)) ||
        user.IsInRole(nameof(TipoUsuario.Admin));
}
