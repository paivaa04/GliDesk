using GlideskAPI.Configuration;
using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GlideskAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        private readonly IAuthService _authService = authService;

        [HttpPost("register")]
        public async Task<IActionResult> Register(UsuarioCadastroDTO dto, CancellationToken ct)
        {
            var user = await _authService.RegisterAsync(dto, ct);
            return Created("", new { user.Id, user.Email, user.Nome });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(UsuarioLoginDTO dto, CancellationToken ct)
        {
            var resp = await _authService.LoginAsync(dto, ct);
            return Ok(resp);
        }
    }
}
