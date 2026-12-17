using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GlideskAPI.Configuration;
using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace GlideskAPI.Services
{
    public class JwtService(IOptions<JwtSettings> options) : IJwtService
    {
        private readonly JwtSettings _settings = options.Value;

        public AuthResponseDTO GenerateToken(Usuario user)
        {
            var key = new SymmetricSecurityKey(_settings.GetSigningKeyBytes());
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expires = DateTime.UtcNow.AddSeconds(_settings.ExpiresIn);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("nome", user.Nome),
                new Claim("usuarioId", user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.TipoUsuario.ToString())
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expires,
                Issuer = _settings.Issuer,
                Audience = _settings.Audience,
                SigningCredentials = creds
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);

            return new AuthResponseDTO
            {
                Token = tokenHandler.WriteToken(token),
                ExpiresIn = _settings.ExpiresIn,
                Email = user.Email,
                Nome = user.Nome,
                UsuarioId = user.Id
            };
        }
    }
}
