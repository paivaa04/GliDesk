using GlideskAPI.DTO;

namespace GlideskAPI.Interfaces
{
    /// <summary>Usuário que executa a operação, extraído do token JWT.</summary>
    /// <param name="Id">ID do usuário autenticado.</param>
    /// <param name="IsEquipeAtendimento">Atendente, supervisor ou admin: acessa chamados de todos os usuários.</param>
    public sealed record UsuarioContexto(int Id, bool IsEquipeAtendimento);

    public interface IChamadoService
    {
        Task<IEnumerable<ChamadoResponseDTO>> GetAllAsync(UsuarioContexto usuario, CancellationToken ct = default);
        Task<ChamadoResponseDTO?> GetByIdAsync(int id, UsuarioContexto usuario, CancellationToken ct = default);
        Task<int> CreateAsync(ChamadoCriacaoDTO dto, UsuarioContexto usuario, CancellationToken ct = default);
        Task UpdateStatusAsync(int id, int statusId, string comentario, UsuarioContexto usuario, CancellationToken ct = default);
        Task SoftDeleteAsync(int id, UsuarioContexto usuario, CancellationToken ct = default);
    }
}
