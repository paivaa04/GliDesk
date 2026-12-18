using System.Net;
using System.Net.Http.Json;
using GlideskAPI.Enums;
using GlideskAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GlideskAPI.Tests;

public class ChamadosTests : IAsyncLifetime
{
    private readonly GlideskApiFactory _factory = new();
    private int _setorId;

    public async Task InitializeAsync()
    {
        await _factory.InicializarBancoAsync();
        await _factory.ExecutarNoBancoAsync(db =>
        {
            db.Setores.Add(new Setor { Nome = "TI" });
            return Task.CompletedTask;
        });
        await _factory.ExecutarNoBancoAsync(async db => _setorId = (await db.Setores.SingleAsync()).Id);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private async Task<int> CriarChamadoAsync(HttpClient client, object? corpo = null)
    {
        var resp = await client.PostAsJsonAsync("/api/chamados",
            corpo ?? new { setorId = _setorId, titulo = "Sem internet", descricao = "Cabo desconectado", prioridadeId = 1 });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];
    }

    private static Task<HttpResponseMessage> AlterarStatus(HttpClient client, int chamadoId, StatusChamadoId status) =>
        client.PutAsJsonAsync($"/api/chamados/{chamadoId}/status/{(int)status}", "comentário");

    [Theory]
    [InlineData("GET", "/api/chamados")]
    [InlineData("GET", "/api/chamados/1")]
    [InlineData("POST", "/api/chamados")]
    [InlineData("DELETE", "/api/chamados/1")]
    public async Task Endpoints_SemToken_Retornam401(string metodo, string url)
    {
        var resp = await _factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(metodo), url));
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Criar_IgnoraUsuarioIdDoCorpo_UsaUsuarioDoToken()
    {
        var (client, meuId) = await _factory.CriarClienteAutenticadoAsync("eu@teste.com");
        var (_, outroId) = await _factory.CriarClienteAutenticadoAsync("outro@teste.com");

        var id = await CriarChamadoAsync(client, new
        {
            usuarioId = outroId,
            setorId = _setorId,
            titulo = "Tentativa",
            descricao = "Em nome de outro",
            prioridadeId = 1
        });

        await _factory.ExecutarNoBancoAsync(async db =>
        {
            var chamado = await db.Chamados.Include(c => c.Historicos).SingleAsync(c => c.Id == id);
            Assert.Equal(meuId, chamado.UsuarioId);
            Assert.Single(chamado.Historicos);
        });
    }

    [Theory]
    [InlineData(999, 1, null)]   // setor inexistente
    [InlineData(0, 999, null)]   // prioridade inexistente (0 = setor válido)
    [InlineData(0, 1, 999)]      // categoria inexistente
    public async Task Criar_ComReferenciaInvalida_Retorna400(int setorId, int prioridadeId, int? categoriaId)
    {
        var (client, _) = await _factory.CriarClienteAutenticadoAsync("eu@teste.com");
        var resp = await client.PostAsJsonAsync("/api/chamados", new
        {
            setorId = setorId == 0 ? _setorId : setorId,
            prioridadeId,
            categoriaId,
            titulo = "Título",
            descricao = "Descrição"
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task UsuarioComum_VeSomenteOsProprios_EquipeVeTodos()
    {
        var (a, _) = await _factory.CriarClienteAutenticadoAsync("a@teste.com");
        var (b, _) = await _factory.CriarClienteAutenticadoAsync("b@teste.com");
        var (atendente, _) = await _factory.CriarClienteAutenticadoAsync("atendente@teste.com", TipoUsuario.Atendente);

        var idA = await CriarChamadoAsync(a);
        await CriarChamadoAsync(b);

        Assert.Single((await a.GetFromJsonAsync<List<object>>("/api/chamados"))!);
        Assert.Equal(2, (await atendente.GetFromJsonAsync<List<object>>("/api/chamados"))!.Count);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/chamados/{idA}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await atendente.GetAsync($"/api/chamados/{idA}")).StatusCode);
    }

    [Fact]
    public async Task AlterarOuExcluir_ChamadoDeOutroUsuario_Retorna403()
    {
        var (dono, _) = await _factory.CriarClienteAutenticadoAsync("dono@teste.com");
        var (intruso, _) = await _factory.CriarClienteAutenticadoAsync("intruso@teste.com");
        var id = await CriarChamadoAsync(dono);

        Assert.Equal(HttpStatusCode.Forbidden, (await AlterarStatus(intruso, id, StatusChamadoId.Fechado)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await intruso.DeleteAsync($"/api/chamados/{id}")).StatusCode);
    }

    [Fact]
    public async Task AlterarOuExcluir_ChamadoInexistente_Retorna404()
    {
        var (client, _) = await _factory.CriarClienteAutenticadoAsync("eu@teste.com");

        Assert.Equal(HttpStatusCode.NotFound, (await AlterarStatus(client, 999, StatusChamadoId.Fechado)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/chamados/999")).StatusCode);
    }

    [Fact]
    public async Task AlterarStatus_Inexistente_Retorna400()
    {
        var (client, _) = await _factory.CriarClienteAutenticadoAsync("eu@teste.com");
        var id = await CriarChamadoAsync(client);

        Assert.Equal(HttpStatusCode.BadRequest, (await AlterarStatus(client, id, (StatusChamadoId)99)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AlterarStatus(client, id, StatusChamadoId.EmAberto)).StatusCode);
    }

    [Fact]
    public async Task AlterarStatus_FechaEReabre_AjustaDataFechamento()
    {
        var (client, _) = await _factory.CriarClienteAutenticadoAsync("eu@teste.com");
        var id = await CriarChamadoAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await AlterarStatus(client, id, StatusChamadoId.Resolvido)).StatusCode);
        var resolvido = await client.GetFromJsonAsync<Dictionary<string, object?>>($"/api/chamados/{id}");
        Assert.NotNull(resolvido!["dataFechamento"]);

        Assert.Equal(HttpStatusCode.NoContent, (await AlterarStatus(client, id, StatusChamadoId.EmAtendimento)).StatusCode);
        var reaberto = await client.GetFromJsonAsync<Dictionary<string, object?>>($"/api/chamados/{id}");
        Assert.Null(reaberto!["dataFechamento"]);
    }

    [Fact]
    public async Task Excluir_RemoveDaListagem()
    {
        var (client, _) = await _factory.CriarClienteAutenticadoAsync("eu@teste.com");
        var id = await CriarChamadoAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/chamados/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/chamados/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/chamados/{id}")).StatusCode);
    }
}
