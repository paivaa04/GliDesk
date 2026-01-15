using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GlideskAPI.Interfaces;

namespace GlideskAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        private readonly IAuthService _authService = authService;

        [HttpPost("register")]
        public IActionResult Register(UsuarioCadastroDTO dto)
        {
            var user = _authService.Register(dto);
            return Created("", new { user.Id, user.Email, user.Nome });
        }

        [HttpPost("login")]
        public IActionResult Login(UsuarioLoginDTO dto)
        {
            var resp = _authService.Login(dto);
            return Ok(resp);
        }
    }
}