using GlideskAPI.DTO;

namespace GlideskAPI.Interfaces
{
    public interface IChamadoService
    {
        Task<IEnumerable<ChamadoResponseDTO>> GetAllAsync();
        Task<ChamadoResponseDTO?> GetByIdAsync(int id);
        Task<int> CreateAsync(ChamadoCriacaoDTO dto);
        Task UpdateStatusAsync(int id, int statusId, int? usuarioId, string comentario);
        Task SoftDeleteAsync(int id);
    }
}
