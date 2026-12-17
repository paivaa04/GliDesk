using System.ComponentModel.DataAnnotations;

namespace GlideskAPI.DTO
{
    /// <summary>
    /// Dados para abrir um chamado. O solicitante é sempre o usuário do token JWT;
    /// um campo "usuarioId" enviado no corpo é ignorado.
    /// </summary>
    public class ChamadoCriacaoDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "Informe um setor válido.")]
        public int SetorId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Informe uma categoria válida.")]
        public int? CategoriaId { get; set; }

        [Required, StringLength(200, MinimumLength = 3)]
        public string Titulo { get; set; } = string.Empty;

        [Required, StringLength(10_000, MinimumLength = 3)]
        public string Descricao { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Informe uma prioridade válida.")]
        public int PrioridadeId { get; set; }
    }
}
