using GlideskAPI.Validation;

namespace GlideskAPI.Tests;

public class CpfAttributeTests
{
    [Theory]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-26", false)]
    [InlineData("111.111.111-11", false)]
    [InlineData("1234", false)]
    [InlineData("529a982b247c25", false)]
    public void IsCpfValido(string cpf, bool esperado) => Assert.Equal(esperado, CpfAttribute.IsCpfValido(cpf));
}
