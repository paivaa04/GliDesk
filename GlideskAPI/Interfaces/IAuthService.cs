using GlideskAPI.DTO;
using GlideskAPI.Models;

namespace GlideskAPI.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDTO> LoginAsync(UsuarioLoginDTO dto, CancellationToken ct = default);
    Task<Usuario> RegisterAsync(UsuarioCadastroDTO dto, CancellationToken ct = default);
}
