using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GlideskAPI.Services
{
    public class ChamadoService(AppDbContext ctx) : IChamadoService
    {
        private readonly AppDbContext _ctx = ctx;

        public async Task<IEnumerable<ChamadoResponseDTO>> GetAllAsync()
        {
            var list = await _ctx.Chamados
                .Where(c => !c.IsDeleted)
                .Include(c => c.Prioridade)
                .Include(c => c.Status)
                .Include(c => c.Usuario)
                .Include(c => c.Setor)
                .ToListAsync();

            return list.Select(c => new ChamadoResponseDTO
            {
                Id = c.Id,
                UsuarioId = c.UsuarioId,
                SetorId = c.SetorId,
                CategoriaId = c.CategoriaId,
                Titulo = c.Titulo,
                Descricao = c.Descricao,
                PrioridadeId = c.PrioridadeId,
                StatusId = c.StatusId,
                DataAbertura = c.DataAbertura,
                DataFechamento = c.DataFechamento
            });
        }

        public async Task<ChamadoResponseDTO?> GetByIdAsync(int id)
        {
            var c = await _ctx.Chamados
                .Where(x => !x.IsDeleted && x.Id == id)
                .Select(c => new ChamadoResponseDTO
                {
                    Id = c.Id,
                    UsuarioId = c.UsuarioId,
                    SetorId = c.SetorId,
                    CategoriaId = c.CategoriaId,
                    Titulo = c.Titulo,
                    Descricao = c.Descricao,
                    PrioridadeId = c.PrioridadeId,
                    StatusId = c.StatusId,
                    DataAbertura = c.DataAbertura,
                    DataFechamento = c.DataFechamento
                })
                .FirstOrDefaultAsync();

            return c;
        }

        public async Task<int> CreateAsync(ChamadoCriacaoDTO dto)
        {
            var usuario = await _ctx.Usuarios.FindAsync(dto.UsuarioId);
            if (usuario == null)
                throw new ArgumentException("Usuário inválido");

            var chamado = new Chamado
            {
                UsuarioId = dto.UsuarioId,
                SetorId = dto.SetorId,
                CategoriaId = dto.CategoriaId,
                Titulo = dto.Titulo,
                Descricao = dto.Descricao,
                PrioridadeId = dto.PrioridadeId,
                StatusId = 1 // Em Aberto
            };

            _ctx.Chamados.Add(chamado);
            await _ctx.SaveChangesAsync();

            _ctx.ChamadoHistoricos.Add(new ChamadoHistorico
            {
                ChamadoId = chamado.Id,
                UsuarioId = dto.UsuarioId,
                OldStatusId = null!,
                NewStatusId = chamado.StatusId,
                Comentario = "Abertura do chamado"
            });

            await _ctx.SaveChangesAsync();

            return chamado.Id;
        }

        public async Task UpdateStatusAsync(int id, int statusId, int? usuarioId, string comentario)
        {
            var chamado = await _ctx.Chamados.FindAsync(id);
            if (chamado == null)
                throw new KeyNotFoundException("Chamado não encontrado");

            var oldStatus = chamado.StatusId;
            chamado.StatusId = statusId;

            if (statusId == 4 || statusId == 5)
                chamado.DataFechamento = DateTime.UtcNow;

            chamado.UpdatedAt = DateTime.UtcNow;

            _ctx.Chamados.Update(chamado);

            _ctx.ChamadoHistoricos.Add(new ChamadoHistorico
            {
                ChamadoId = chamado.Id,
                UsuarioId = usuarioId,
                OldStatusId = oldStatus,
                NewStatusId = statusId,
                Comentario = comentario
            });

            await _ctx.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var chamado = await _ctx.Chamados.FindAsync(id);
            if (chamado == null)
                throw new KeyNotFoundException("Chamado não encontrado");

            chamado.IsDeleted = true;
            chamado.UpdatedAt = DateTime.UtcNow;

            _ctx.Chamados.Update(chamado);
            await _ctx.SaveChangesAsync();
        }
    }
}