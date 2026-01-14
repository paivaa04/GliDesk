using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;

namespace GlideskAPI.Interfaces
{
    public interface IJwtService
    {
        AuthResponseDTO GenerateToken(Usuario user);

    }
}


