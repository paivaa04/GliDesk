using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Models;
using Microsoft.AspNetCore.Identity;

namespace GlideskAPI.Interfaces;

public interface IAuthService
{
    AuthResponseDTO Login(UsuarioLoginDTO dto);
    Usuario Register(UsuarioCadastroDTO dto);
}