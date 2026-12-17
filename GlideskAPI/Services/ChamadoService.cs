using System.Linq.Expressions;
using GlideskAPI.Data;
using GlideskAPI.DTO;
using GlideskAPI.Enums;
using GlideskAPI.Exceptions;
using GlideskAPI.Interfaces;
using GlideskAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GlideskAPI.Services
{
    public class ChamadoService(AppDbContext ctx) : IChamadoService
    {
        private readonly AppDbContext _ctx = ctx;

        private static readonly Expression<Func<Chamado, ChamadoResponseDTO>> ParaResponse = c => new ChamadoResponseDTO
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
        };

        public async Task<IEnumerable<ChamadoResponseDTO>> GetAllAsync(UsuarioContexto usuario, CancellationToken ct = default)
        {
            // Chamados excluídos já são filtrados pelo HasQueryFilter do AppDbContext.
            return await VisiveisPara(usuario)
                .OrderByDescending(c => c.DataAbertura)
                .Select(ParaResponse)
                .ToListAsync(ct);
        }

        public async Task<ChamadoResponseDTO?> GetByIdAsync(int id, UsuarioContexto usuario, CancellationToken ct = default)
        {
            // Chamado de outro usuário é tratado como inexistente, para não revelar que ele existe.
            return await VisiveisPara(usuario)
                .Where(c => c.Id == id)
                .Select(ParaResponse)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<int> CreateAsync(ChamadoCriacaoDTO dto, UsuarioContexto usuario, CancellationToken ct = default)
        {
            if (!await _ctx.Usuarios.AnyAsync(u => u.Id == usuario.Id && u.IsActive, ct))
                throw new UnauthorizedException("Usuário inválido ou inativo.");

            if (!await _ctx.Setores.AnyAsync(s => s.Id == dto.SetorId, ct))
                throw new BadRequestException("Setor não encontrado.");

            if (!await _ctx.Prioridades.AnyAsync(p => p.Id == dto.PrioridadeId, ct))
                throw new BadRequestException("Prioridade não encontrada.");

            if (dto.CategoriaId is int categoriaId &&
                !await _ctx.Categorias.AnyAsync(c => c.Id == categoriaId && c.SetorId == dto.SetorId, ct))
                throw new BadRequestException("Categoria não encontrada para o setor informado.");

            var chamado = new Chamado
            {
                UsuarioId = usuario.Id,
                SetorId = dto.SetorId,
                CategoriaId = dto.CategoriaId,
                Titulo = dto.Titulo.Trim(),
                Descricao = dto.Descricao.Trim(),
                PrioridadeId = dto.PrioridadeId,
                StatusId = (int)StatusChamadoId.EmAberto
            };

            // Chamado e histórico são gravados no mesmo SaveChanges (mesma transação).
            chamado.Historicos.Add(new ChamadoHistorico
            {
                UsuarioId = usuario.Id,
                NewStatusId = chamado.StatusId,
                Comentario = "Abertura do chamado"
            });

            _ctx.Chamados.Add(chamado);
            await _ctx.SaveChangesAsync(ct);

            return chamado.Id;
        }

        public async Task UpdateStatusAsync(int id, int statusId, string comentario, UsuarioContexto usuario, CancellationToken ct = default)
        {
            var chamado = await ObterParaAlteracaoAsync(id, usuario, ct);

            if (!await _ctx.StatusChamados.AnyAsync(s => s.Id == statusId, ct))
                throw new BadRequestException("Status não encontrado.");

            if (chamado.StatusId == statusId)
                throw new BadRequestException("O chamado já está nesse status.");

            var oldStatus = chamado.StatusId;
            chamado.StatusId = statusId;

            if (IsStatusFinal(statusId))
                chamado.DataFechamento ??= DateTime.UtcNow; // Resolvido -> Fechado mantém a data original.
            else
                chamado.DataFechamento = null;              // Chamado reaberto.

            chamado.UpdatedAt = DateTime.UtcNow;

            chamado.Historicos.Add(new ChamadoHistorico
            {
                UsuarioId = usuario.Id,
                OldStatusId = oldStatus,
                NewStatusId = statusId,
                Comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim()
            });

            await _ctx.SaveChangesAsync(ct);
        }

        public async Task SoftDeleteAsync(int id, UsuarioContexto usuario, CancellationToken ct = default)
        {
            var chamado = await ObterParaAlteracaoAsync(id, usuario, ct);

            chamado.IsDeleted = true;
            chamado.UpdatedAt = DateTime.UtcNow;

            await _ctx.SaveChangesAsync(ct);
        }

        private IQueryable<Chamado> VisiveisPara(UsuarioContexto usuario)
        {
            var query = _ctx.Chamados.AsNoTracking();
            return usuario.IsEquipeAtendimento ? query : query.Where(c => c.UsuarioId == usuario.Id);
        }

        /// <summary>Busca o chamado e garante que o usuário é o solicitante ou da equipe de atendimento.</summary>
        private async Task<Chamado> ObterParaAlteracaoAsync(int id, UsuarioContexto usuario, CancellationToken ct)
        {
            var chamado = await _ctx.Chamados.FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException("Chamado não encontrado.");

            if (!usuario.IsEquipeAtendimento && chamado.UsuarioId != usuario.Id)
                throw new ForbiddenException("Você não tem permissão para alterar este chamado.");

            return chamado;
        }

        private static bool IsStatusFinal(int statusId) =>
            statusId is (int)StatusChamadoId.Resolvido or (int)StatusChamadoId.Fechado;
    }
}
