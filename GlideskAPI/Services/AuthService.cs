using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Enums;
using GlideskAPI.Exceptions;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;
using GlideskAPI.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GlideskAPI.Services
{
    public class AuthService(
        AppDbContext ctx,
        IJwtService jwtService,
        IPasswordHasher<Usuario> passwordHasher) : IAuthService
    {
        private const string CredenciaisInvalidas = "E-mail ou senha inválidos.";

        private readonly AppDbContext _ctx = ctx;
        private readonly IJwtService _jwtService = jwtService;
        private readonly IPasswordHasher<Usuario> _passwordHasher = passwordHasher;

        public async Task<Usuario> RegisterAsync(UsuarioCadastroDTO dto, CancellationToken ct = default)
        {
            var email = NormalizarEmail(dto.Email);
            var userCode = dto.UserCode.Trim();

            if (await _ctx.Usuarios.AnyAsync(u => u.Email == email, ct))
                throw new ConflictException("E-mail já cadastrado.");

            if (await _ctx.Usuarios.AnyAsync(u => u.UserCode == userCode, ct))
                throw new ConflictException("Código de usuário já cadastrado.");

            var user = new Usuario
            {
                Nome = dto.Nome.Trim(),
                Email = email,
                UserCode = userCode,
                CPF = string.IsNullOrWhiteSpace(dto.CPF) ? null : CpfAttribute.SomenteDigitos(dto.CPF),
                Telefone = string.IsNullOrWhiteSpace(dto.Telefone) ? null : dto.Telefone.Trim(),
                // O cadastro público cria sempre um usuário comum; perfis de equipe são atribuídos por um administrador.
                TipoUsuario = TipoUsuario.Usuario
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Senha);
            _ctx.Usuarios.Add(user);
            await _ctx.SaveChangesAsync(ct);

            return user;
        }

        public async Task<AuthResponseDTO> LoginAsync(UsuarioLoginDTO dto, CancellationToken ct = default)
        {
            var email = NormalizarEmail(dto.Email);
            var user = await _ctx.Usuarios.SingleOrDefaultAsync(u => u.Email == email, ct);

            // Mesma mensagem para e-mail inexistente, senha errada ou conta inativa: não revela quais e-mails existem.
            if (user is null || !user.IsActive)
                throw new UnauthorizedException(CredenciaisInvalidas);

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Senha);

            if (result == PasswordVerificationResult.Failed)
                throw new UnauthorizedException(CredenciaisInvalidas);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, dto.Senha);
                user.UpdatedAt = DateTime.UtcNow;
                await _ctx.SaveChangesAsync(ct);
            }

            return _jwtService.GenerateToken(user);
        }

        private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
    }
}
