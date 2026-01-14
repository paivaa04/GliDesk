using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GlideskAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChamadosController(IChamadoService service) : ControllerBase
    {
        private readonly IChamadoService _service = service;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var resp = await _service.GetAllAsync();
            return Ok(resp);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var resp = await _service.GetByIdAsync(id);
            if (resp == null) return NotFound();
            return Ok(resp);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create(ChamadoCriacaoDTO dto)
        {
            var id = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id }, new { id });
        }

        [Authorize]
        [HttpPut("{id:int}/status/{statusId:int}")]
        public async Task<IActionResult> UpdateStatus(
            int id,
            int statusId,
            [FromBody] string comentario)
        {
            var userId = int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var u) ? u : (int?)null;

            await _service.UpdateStatusAsync(id, statusId, userId, comentario);
            return NoContent();
        }

        [Authorize]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            await _service.SoftDeleteAsync(id);
            return NoContent();
        }
    }
}