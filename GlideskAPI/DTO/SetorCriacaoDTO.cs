using System.ComponentModel.DataAnnotations;

namespace GlideskAPI.DTO
{
    public class SetorCriacaoDTO
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Nome { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Descricao { get; set; }
    }
}
