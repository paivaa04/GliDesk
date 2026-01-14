using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;

namespace GlideskAPI.Services
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _config;

        public JwtService(IConfiguration config)
        {
            _config = config;
        }

        public AuthResponseDTO GenerateToken(Usuario user)
        {
            var jwtSection = _config.GetSection("Jwt");
            var secret = jwtSection.GetValue<string>("Secret");
            if (string.IsNullOrEmpty(secret))
                throw new InvalidOperationException("JWT secret not configured");

            var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expiresInSeconds = jwtSection.GetValue<int?>("ExpiresIn") ?? 3600;
            var expires = DateTime.UtcNow.AddSeconds(expiresInSeconds);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim("nome", user.Nome ?? string.Empty),
                new Claim("usuarioId", user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.TipoUsuario.ToString())
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expires,
                Issuer = jwtSection.GetValue<string>("Issuer"),
                Audience = jwtSection.GetValue<string>("Audience"),
                SigningCredentials = creds
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return new AuthResponseDTO
            {
                Token = tokenString,
                ExpiresIn = (int)(expires - DateTime.UtcNow).TotalSeconds,
                Email = user.Email ?? string.Empty,
                Nome = user.Nome ?? string.Empty,
                UsuarioId = user.Id
            };
        }
    }
}