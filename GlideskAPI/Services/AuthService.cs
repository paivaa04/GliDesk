using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;
using Microsoft.AspNetCore.Identity;

namespace GlideskAPI.Services
{
    public class AuthService(
        AppDbContext ctx,
        IJwtService jwtService,
        IPasswordHasher<Usuario> passwordHasher) : IAuthService
    {
        private readonly AppDbContext _ctx = ctx;
        private readonly IJwtService _jwtService = jwtService;
        private readonly IPasswordHasher<Usuario> _passwordHasher = passwordHasher;

        public Usuario Register(UsuarioCadastroDTO dto)
        {
            if (_ctx.Usuarios.Any(u => u.Email == dto.Email))
                throw new Exception("Email já cadastrado");

            var user = new Usuario
            {
                Nome = dto.Nome,
                Email = dto.Email,
                UserCode = dto.UserCode,
                CPF = dto.CPF,
                Telefone = dto.Telefone,
                TipoUsuario = 1
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Senha);
            _ctx.Usuarios.Add(user);
            _ctx.SaveChanges();

            return user;
        }

        public AuthResponseDTO Login(UsuarioLoginDTO dto)
        {
            var user = _ctx.Usuarios.SingleOrDefault(u => u.Email == dto.Email)
                ?? throw new UnauthorizedAccessException();

            var result = _passwordHasher.VerifyHashedPassword(
                user, user.PasswordHash, dto.Senha);

            if (result == PasswordVerificationResult.Failed)
                throw new UnauthorizedAccessException();

            return _jwtService.GenerateToken(user);
        }
    }
}