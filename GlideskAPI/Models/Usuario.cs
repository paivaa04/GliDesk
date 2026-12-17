using GlideskAPI.Enums;

namespace GlideskAPI.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string UserCode { get; set; } = string.Empty;
        public string? CPF { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? Telefone { get; set; }

        public TipoUsuario TipoUsuario { get; set; } = TipoUsuario.Usuario;
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<Chamado> Chamados { get; set; } = new List<Chamado>();
    }
}
