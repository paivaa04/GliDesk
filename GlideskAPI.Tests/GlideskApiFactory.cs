using System.Net.Http.Headers;
using System.Net.Http.Json;
using GlideskAPI.Data;
using GlideskAPI.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GlideskAPI.Tests;

/// <summary>Sobe a API real com banco EF InMemory isolado por instância.</summary>
public class GlideskApiFactory : WebApplicationFactory<Program>
{
    public const string SegredoValido = "segredo-de-teste-com-mais-de-32-bytes-0123456789";

    private readonly string _secret;
    private readonly string _dbName = $"glidesk-tests-{Guid.NewGuid()}";

    public GlideskApiFactory() : this(SegredoValido) { }

    public GlideskApiFactory(string secret) => _secret = secret;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Secret", _secret);
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");

        builder.ConfigureServices(services =>
        {
            // Remove o registro do SQL Server (DbContextOptions e, no EF 9, IDbContextOptionsConfiguration<T>).
            var registrosDoBanco = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                            (d.ServiceType.IsGenericType &&
                             d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration") &&
                             d.ServiceType.GenericTypeArguments[0] == typeof(AppDbContext)))
                .ToList();
            foreach (var registro in registrosDoBanco)
                services.Remove(registro);

            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_dbName));
        });
    }

    /// <summary>Cria o banco (aplica os seeds de Status e Prioridade).</summary>
    public async Task InicializarBancoAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }

    public async Task ExecutarNoBancoAsync(Func<AppDbContext, Task> acao)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await acao(db);
        await db.SaveChangesAsync();
    }

    /// <summary>Cadastra um usuário e devolve um HttpClient autenticado com o token dele.</summary>
    public async Task<(HttpClient Client, int UsuarioId)> CriarClienteAutenticadoAsync(
        string email, TipoUsuario tipo = TipoUsuario.Usuario)
    {
        var client = CreateClient();
        const string senha = "SenhaForte123";

        var cadastro = await client.PostAsJsonAsync("/api/auth/register", new
        {
            nome = "Usuário Teste",
            userCode = email,
            email,
            senha
        });
        cadastro.EnsureSuccessStatusCode();

        if (tipo != TipoUsuario.Usuario)
            await ExecutarNoBancoAsync(async db =>
                (await db.Usuarios.SingleAsync(u => u.Email == email)).TipoUsuario = tipo);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, senha });
        login.EnsureSuccessStatusCode();
        var auth = (await login.Content.ReadFromJsonAsync<AuthResposta>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth.UsuarioId);
    }

    public sealed record AuthResposta(string Token, int UsuarioId);
}
