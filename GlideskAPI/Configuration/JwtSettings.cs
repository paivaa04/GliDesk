using System.ComponentModel.DataAnnotations;
using System.Text;

namespace GlideskAPI.Configuration;

/// <summary>
/// Configuração do JWT (seção "Jwt"). Validada na inicialização: a API não sobe com segredo ausente ou fraco.
/// </summary>
public sealed class JwtSettings : IValidatableObject
{
    public const string SectionName = "Jwt";

    /// <summary>HS256 exige chave de pelo menos 256 bits.</summary>
    public const int MinSecretBytes = 32;

    [Required(AllowEmptyStrings = false)]
    public string Issuer { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Audience { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false, ErrorMessage =
        "Jwt:Secret não configurado. Use 'dotnet user-secrets set \"Jwt:Secret\" \"<valor>\"' em desenvolvimento " +
        "ou a variável de ambiente Jwt__Secret em produção.")]
    public string Secret { get; init; } = string.Empty;

    /// <summary>Validade do token em segundos.</summary>
    [Range(60, 60 * 60 * 24)]
    public int ExpiresIn { get; init; } = 3600;

    public byte[] GetSigningKeyBytes() => Encoding.UTF8.GetBytes(Secret);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(Secret) && GetSigningKeyBytes().Length < MinSecretBytes)
            yield return new ValidationResult(
                $"Jwt:Secret deve ter pelo menos {MinSecretBytes} bytes.", [nameof(Secret)]);
    }
}
