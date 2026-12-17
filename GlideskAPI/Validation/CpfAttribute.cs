using System.ComponentModel.DataAnnotations;

namespace GlideskAPI.Validation;

/// <summary>Valida CPF (com ou sem máscara) pelos dígitos verificadores. Valor nulo ou vazio é aceito.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class CpfAttribute() : ValidationAttribute("CPF inválido.")
{
    public override bool IsValid(object? value)
    {
        if (value is not string texto || string.IsNullOrWhiteSpace(texto))
            return true;

        return IsCpfValido(texto);
    }

    public static string SomenteDigitos(string cpf) => new(cpf.Where(char.IsAsciiDigit).ToArray());

    public static bool IsCpfValido(string cpf)
    {
        if (cpf.Any(c => !char.IsAsciiDigit(c) && c is not ('.' or '-')))
            return false;

        var d = SomenteDigitos(cpf);
        if (d.Length != 11 || d.Distinct().Count() == 1)
            return false;

        return d[9] - '0' == DigitoVerificador(d, 9) && d[10] - '0' == DigitoVerificador(d, 10);
    }

    private static int DigitoVerificador(string digitos, int quantidade)
    {
        var soma = 0;
        for (var i = 0; i < quantidade; i++)
            soma += (digitos[i] - '0') * (quantidade + 1 - i);

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
