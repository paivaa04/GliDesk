using GlideskAPI.DTO;
using GlideskAPI.Extensions;
using GlideskAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GlideskAPI.Controllers
{
    /// <summary>
    /// Chamados. Usuários comuns acessam só os próprios chamados; a equipe de atendimento acessa todos.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ChamadosController(IChamadoService service) : ControllerBase
    {
        private readonly IChamadoService _service = service;

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            var resp = await _service.GetAllAsync(UsuarioAtual, ct);
            return Ok(resp);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
        {
            var resp = await _service.GetByIdAsync(id, UsuarioAtual, ct);
            return resp is null ? NotFound() : Ok(resp);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ChamadoCriacaoDTO dto, CancellationToken ct)
        {
            var id = await _service.CreateAsync(dto, UsuarioAtual, ct);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        /// <summary>Altera o status. O corpo é uma string JSON com o comentário, ex.: <c>"Em análise"</c>.</summary>
        [HttpPut("{id:int}/status/{statusId:int}")]
        public async Task<IActionResult> UpdateStatus(int id, int statusId, [FromBody] string comentario, CancellationToken ct)
        {
            await _service.UpdateStatusAsync(id, statusId, comentario, UsuarioAtual, ct);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> SoftDelete(int id, CancellationToken ct)
        {
            await _service.SoftDeleteAsync(id, UsuarioAtual, ct);
            return NoContent();
        }

        private UsuarioContexto UsuarioAtual => new(User.GetUsuarioId(), User.IsEquipeAtendimento());
    }
}
