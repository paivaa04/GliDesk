using System.Net;
using System.Net.Http.Json;

namespace GlideskAPI.Tests;

public class AuthTests : IAsyncLifetime
{
    private readonly GlideskApiFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _factory.InicializarBancoAsync();
        _client = _factory.CreateClient();
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private Task<HttpResponseMessage> Cadastrar(string email, string userCode, string senha = "SenhaForte123", string? cpf = null) =>
        _client.PostAsJsonAsync("/api/auth/register", new { nome = "Fulano", userCode, email, senha, cpf });

    [Fact]
    public async Task Cadastro_Valido_Retorna201()
    {
        var resp = await Cadastrar("ok@teste.com", "u1", cpf: "529.982.247-25");
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
    }

    [Theory]
    [InlineData("nao-e-email", "SenhaForte123", null)]
    [InlineData("a@teste.com", "1", null)]
    [InlineData("a@teste.com", "SenhaForte123", "111.111.111-11")]
    public async Task Cadastro_Invalido_Retorna400(string email, string senha, string? cpf)
    {
        var resp = await Cadastrar(email, "u1", senha, cpf);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Cadastro_EmailDuplicado_Retorna409_IgnorandoMaiusculas()
    {
        await Cadastrar("dup@teste.com", "u1");
        var resp = await Cadastrar("DUP@teste.com", "u2");
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Cadastro_UserCodeDuplicado_Retorna409()
    {
        await Cadastrar("a@teste.com", "mesmo");
        var resp = await Cadastrar("b@teste.com", "mesmo");
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Login_SenhaErrada_Retorna401ComProblemDetails()
    {
        await Cadastrar("login@teste.com", "u1");
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { email = "login@teste.com", senha = "errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        Assert.Equal("application/problem+json", resp.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_EmailInexistente_Retorna401()
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { email = "ninguem@teste.com", senha = "SenhaForte123" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Login_UsuarioInativo_Retorna401()
    {
        await Cadastrar("inativo@teste.com", "u1");
        await _factory.ExecutarNoBancoAsync(db =>
        {
            db.Usuarios.Single(u => u.Email == "inativo@teste.com").IsActive = false;
            return Task.CompletedTask;
        });

        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { email = "inativo@teste.com", senha = "SenhaForte123" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Login_Valido_RetornaTokenComExpiracaoConfigurada()
    {
        await Cadastrar("valido@teste.com", "u1");
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new { email = "valido@teste.com", senha = "SenhaForte123" });

        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.False(string.IsNullOrEmpty(body!["token"].ToString()));
        Assert.Equal("3600", body["expiresIn"].ToString());
    }
}
