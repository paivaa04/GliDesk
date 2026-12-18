using GlideskAPI.Configuration;
using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Exceptions;
using GlideskAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GlideskAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SetoresController(AppDbContext ctx) : ControllerBase
    {
        private readonly AppDbContext _ctx = ctx;

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            var setores = await _ctx.Setores
                .AsNoTracking()
                .OrderBy(s => s.Nome)
                .ToListAsync(ct);

            return Ok(setores);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
        {
            var setor = await _ctx.Setores
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id, ct)
                ?? throw new NotFoundException("Setor não encontrado.");

            return Ok(setor);
        }

        /// <summary>Cria um setor. Restrito a supervisores e administradores.</summary>
        [Authorize(Policy = AuthorizationPolicies.Gestao)]
        [HttpPost]
        public async Task<IActionResult> Create(SetorCriacaoDTO dto, CancellationToken ct)
        {
            var nome = dto.Nome.Trim();

            if (await _ctx.Setores.AnyAsync(s => s.Nome == nome, ct))
                throw new ConflictException("Já existe um setor com esse nome.");

            var setor = new Setor
            {
                Nome = nome,
                Descricao = string.IsNullOrWhiteSpace(dto.Descricao) ? null : dto.Descricao.Trim()
            };

            _ctx.Setores.Add(setor);
            await _ctx.SaveChangesAsync(ct);

            return CreatedAtAction(nameof(GetById), new { id = setor.Id }, setor);
        }
    }
}
