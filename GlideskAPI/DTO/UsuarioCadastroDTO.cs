using System.ComponentModel.DataAnnotations;
using GlideskAPI.Validation;

namespace GlideskAPI.DTO
{
    public class UsuarioCadastroDTO
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Nome { get; set; } = string.Empty;

        [Required, StringLength(50, MinimumLength = 1)]
        public string UserCode { get; set; } = string.Empty;

        [Cpf]
        public string? CPF { get; set; }

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(128, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 128 caracteres.")]
        public string Senha { get; set; } = string.Empty;

        [Phone, StringLength(20)]
        public string? Telefone { get; set; }
    }
}
