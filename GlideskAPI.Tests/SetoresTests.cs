using System.Net;
using System.Net.Http.Json;
using GlideskAPI.Enums;

namespace GlideskAPI.Tests;

public class SetoresTests : IAsyncLifetime
{
    private readonly GlideskApiFactory _factory = new();

    public Task InitializeAsync() => _factory.InicializarBancoAsync();

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Criar_SemToken_Retorna401()
    {
        var resp = await _factory.CreateClient().PostAsJsonAsync("/api/setores", new { nome = "TI" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Criar_UsuarioComum_Retorna403()
    {
        var (client, _) = await _factory.CriarClienteAutenticadoAsync("comum@teste.com");
        var resp = await client.PostAsJsonAsync("/api/setores", new { nome = "TI" });
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Criar_NomeDuplicadoComEspacos_Retorna409()
    {
        var (admin, _) = await _factory.CriarClienteAutenticadoAsync("admin@teste.com", TipoUsuario.Admin);

        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/setores", new { nome = "TI" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/setores", new { nome = "  TI  " })).StatusCode);
    }

    [Fact]
    public async Task BuscarInexistente_Retorna404()
    {
        var resp = await _factory.CreateClient().GetAsync("/api/setores/999");
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}
