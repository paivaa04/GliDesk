using GlideskAPI.Enums;

namespace GlideskAPI.Configuration;

public static class AuthorizationPolicies
{
    /// <summary>Supervisores e administradores: cadastros de apoio, como setores.</summary>
    public const string Gestao = "Gestao";

    public static readonly string[] PerfisGestao = [nameof(TipoUsuario.Supervisor), nameof(TipoUsuario.Admin)];
}

public static class RateLimitPolicies
{
    /// <summary>Limite por IP para login e cadastro (proteção contra força bruta).</summary>
    public const string Auth = "auth";
}
