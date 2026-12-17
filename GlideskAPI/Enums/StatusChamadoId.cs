namespace GlideskAPI.Enums;

/// <summary>IDs da tabela StatusChamado (seed em AppDbContext e NovoBanco.sql).</summary>
public enum StatusChamadoId
{
    EmAberto = 1,
    EmAtendimento = 2,
    AguardandoCliente = 3,
    Resolvido = 4,
    Fechado = 5
}
