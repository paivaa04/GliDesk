using Microsoft.Extensions.Options;

namespace GlideskAPI.Tests;

public class ConfiguracaoTests
{
    [Theory]
    [InlineData("")]
    [InlineData("curto")]
    public void Api_NaoInicia_ComSegredoJwtAusenteOuCurto(string segredo)
    {
        using var factory = new GlideskApiFactory(segredo);

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Fact]
    public async Task Swagger_DesabilitadoForaDeDevelopment()
    {
        using var factory = new GlideskApiFactory();
        var resp = await factory.CreateClient().GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(System.Net.HttpStatusCode.NotFound, resp.StatusCode);
    }
}
