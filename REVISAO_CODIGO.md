# Revisão de Código — GliDesk API

**Data:** 14/12/2026 · **Commit revisado:** `8ad2561` (branch `main`)
**Escopo:** todo o repositório (código C#, configuração, scripts SQL, arquivos de publicação e README).

## Como a revisão foi feita

1. Leitura integral de todos os arquivos versionados.
2. **Compilação:** o ambiente não tinha acesso ao SDK .NET 9, então foi compilada uma cópia temporária com `net8.0`; nenhuma API exclusiva do .NET 9 é usada. Resultado: **0 erros e 12 avisos** (CS8618, nulabilidade nos DTOs).
3. **Execução:** a mesma cópia rodou com o EF Core InMemory no lugar do SQL Server, e os endpoints foram chamados com `curl`. Os achados marcados com ✅ foram **reproduzidos em execução**.

Legenda de severidade: 🔴 Crítico · 🟠 Alto · 🟡 Médio · 🔵 Baixo/estilo

---

## 1. 🔴 Segurança: credenciais expostas (ação imediata)

| # | Arquivo | Problema |
|---|---------|----------|
| 1.1 | `GlideskAPI/Properties/PublishProfiles/ChamadosAPITickets - Web Deploy.pubxml.user`, `... Web Deploy1.pubxml.user`, `... Web Deploy2.pubxml.user` | **Connection string do Azure SQL com usuário e senha em texto puro** (`User ID=CloudSA...;Password=...`). **O repositório é público**, e o arquivo está no histórico desde o commit `5c2b684` (30/11/2025). |
| 1.2 | `*.pubxml`, `serviceDependencies.*.json(.user)`, `ServiceDependencies/**/*.arm.json` | Expõem o ID da assinatura Azure, os grupos de recursos e os nomes do servidor e do banco. Não são senhas, mas facilitam ataques direcionados. |
| 1.3 | `.gitignore` | Ignora `*.user`, `appsettings*.json` e `Properties/launchSettings.json`, **mas esses arquivos já estavam versionados**. O `.gitignore` não afeta arquivos já rastreados, e por isso os segredos continuam no repositório. |

**O que fazer:**
1. **Trocar agora a senha** do login SQL `CloudSA...` no Azure (ou desativar esse login e usar Managed Identity, que já aparece como opção nos próprios perfis).
2. Remover os arquivos do índice: `git rm --cached` em `*.user`, `PublishProfiles/` e `ServiceDependencies/`.
3. Limpar o histórico com `git filter-repo` ou BFG. Apagar só no commit mais recente não basta, porque o histórico continua público.
4. Corrigir o `.gitignore` (ver seção 7).

---

## 2. 🔴/🟠 Erros de execução confirmados

| # | Local | Problema | Evidência |
|---|-------|----------|-----------|
| 2.1 ✅ | `Program.cs:84-87` + `appsettings.json:5` | `Jwt:Secret` é `""` no `appsettings.json`. `GetValue<string>` devolve `""` (e não `null`), então o `?? throw` **nunca dispara**. A chave vazia só estoura quando o middleware de autenticação roda: **toda requisição, até as anônimas, retorna 500**. | `GET /api/setores` → **500** |
| 2.2 ✅ | `JwtService.cs:29-30` | O HS256 exige uma chave de pelo menos 32 bytes, e nada valida isso na inicialização. Com uma chave curta, o cadastro funciona e o **login retorna 500**. | segredo `"curto"`: login → **500** |
| 2.3 ✅ | `AuthService.cs:43,49` | Uma senha errada lança `UnauthorizedAccessException`, que nenhum código trata, e a resposta é **500** em vez de **401**. | login com senha errada → **500** |
| 2.4 ✅ | `AuthService.cs:21` | Um e-mail duplicado lança `new Exception(...)` genérica, e a resposta é **500** em vez de **409**. | → **500** |
| 2.5 | `AuthService.cs:20-35` | O `UserCode` duplicado não é verificado. O índice único faz o `SaveChanges` lançar `DbUpdateException`, e a resposta é **500**. | análise |
| 2.6 ✅ | `ChamadoService.cs:98,126` | Um chamado inexistente lança `KeyNotFoundException`, e a resposta é **500** em vez de **404**. | PUT/DELETE no id 999 → **500** |
| 2.7 | `ChamadoService.cs:60-78, 94-119` | `SetorId`, `PrioridadeId`, `CategoriaId` e `statusId` não são validados. Um ID inexistente viola a FK, e a resposta é **500**. Também não se verifica se a categoria pertence ao setor informado. | análise |
| 2.8 | `SetoresController.cs:73,79` | A checagem de duplicidade usa `dto.Nome` **sem `Trim()`**, mas o valor salvo é `dto.Nome.Trim()`. `"TI "` passa pela checagem e esbarra na `UNIQUE` do banco, resultando em 500. | análise |
| 2.9 | Modelos × `NovoBanco.sql` | O script define colunas como **NULL** (`Setores.Descricao`, `Usuarios.CPF`, `Usuarios.Telefone`, `ChamadoHistorico.Comentario`, `Anexos.ContentType`), mas os modelos usam `string` não anulável. Qualquer linha com `NULL` faz o EF lançar `SqlNullValueException` na leitura. | análise |
| 2.10 | Projeto (sem pasta `Migrations/`) | Não há migrations do EF. Por isso os seeds `HasData` em `AppDbContext.cs:46-59` **nunca são aplicados**, e o banco depende do script SQL manual, que diverge do modelo (2.9 e seção 6). Há duas fontes da verdade para o schema. | análise |
| 2.11 | `ChamadosController.cs:43` | `[FromBody] string comentario` só aceita uma string JSON pura (`"texto"`). Um objeto `{"comentario":"..."}` retorna 400, e o contrato fica confuso para o app mobile. | body objeto → **400** |
| 2.12 | `GlideskAPI.http:3` | Chama `/weatherforecast/`, um endpoint do template que não existe. | análise |

> **Causa raiz comum de 2.3–2.8:** a API não tem tratamento global de exceções (`UseExceptionHandler` + `ProblemDetails` / `IExceptionHandler`). Os serviços lançam exceções do .NET usadas como sinal de regra de negócio, e todas acabam virando 500.

---

## 3. 🟠 Segurança e autorização

| # | Local | Problema |
|---|-------|----------|
| 3.1 ✅ | `ChamadoCriacaoDTO.UsuarioId` + `ChamadoService.CreateAsync` | **IDOR:** o dono do chamado vem do corpo da requisição. Um usuário autenticado consegue abrir chamados **em nome de qualquer outro usuário**. O ID deve vir do token (`ClaimTypes.NameIdentifier`). *(Reproduzido: logado como usuário 1, criou-se um chamado para o usuário 2.)* |
| 3.2 ✅ | `ChamadosController.cs:15-28` | `GET /api/chamados` e `GET /api/chamados/{id}` são **anônimos**: qualquer pessoa na internet lê todos os chamados. |
| 3.3 ✅ | `SetoresController.cs:62` | `POST /api/setores` não tem `[Authorize]`, então qualquer pessoa cria setores. |
| 3.4 | `ChamadosController` (PUT/DELETE) | Qualquer usuário autenticado muda o status ou exclui **qualquer** chamado. O claim de *role* é emitido (`JwtService.cs:41`), mas nenhuma `[Authorize(Roles=...)]` ou policy o usa. A role é o número `"1"`, `"2"`..., o que é pouco legível em policies. |
| 3.5 ✅ | `UsuarioCadastroDTO`, `UsuarioLoginDTO` | Não há validação: senha `"1"` e e-mail `"nao-e-email"` foram aceitos. Faltam `[Required]`, `[EmailAddress]`, `[StringLength]`, política mínima de senha e validação de CPF. |
| 3.6 | `AuthService.Login` | Não verifica `IsActive`, então usuários desativados continuam fazendo login. |
| 3.7 | `SetoresController.cs:33,57,93` | Retorna `ex.Message` ao cliente, vazando detalhes internos (SQL, nomes de tabelas). |
| 3.8 | `Program.cs:54-60` | O CORS usa `AllowAnyOrigin()`. Para um app Android nativo o CORS nem é necessário; se houver painel web, restrinja as origens. |
| 3.9 | `Program.cs:116-121` | O Swagger UI fica exposto **em produção**, na raiz do site. Restrinja a `app.Environment.IsDevelopment()` ou proteja o acesso. |
| 3.10 | `Program.cs:87`, `JwtService.cs:29` | `Encoding.ASCII` troca caracteres não ASCII do segredo por `?` e reduz a entropia. Use `Encoding.UTF8`. |
| 3.11 | Geral | Não há rate limiting no `/login` (força bruta). O .NET já traz `AddRateLimiter`. |

---

## 4. 🟡 Código sem função definida (morto) ou ambíguo

| # | Local | Problema |
|---|-------|----------|
| 4.1 | `GlideskAPI.csproj:11` | O pacote **`BCrypt.Net-Next`** está referenciado, mas **não é usado**: o hash vem do `PasswordHasher<Usuario>` do Identity. Isso deixa ambíguo qual algoritmo vale. Remova o pacote. |
| 4.2 | `GlideskAPI.csproj:13` | `Microsoft.AspNetCore.OpenApi` não é usado (o projeto usa Swashbuckle). |
| 4.3 | `Models/TokensRevogados.cs`, `DbSet TokensRevogados` | Não há logout, refresh token nem verificação de revogação. Além disso, o token não tem claim `jti` que pudesse ser revogado. O comentário no SQL diz "(refresh tokens)", mas a tabela guarda tokens revogados: o nome e o propósito são ambíguos. |
| 4.4 | `Models/Anexo.cs`, `Models/Categoria.cs` | Têm entidades e tabelas, mas nenhum endpoint e nenhum serviço. O README lista "anexos" como funcionalidade. |
| 4.5 | `appsettings.json:15-17` (`Api:BaseUrl`) | Nunca é lido. A URL também aponta para o App Service antigo (`chamadosapitickets...`), não para o atual (`glideskapi...`). |
| 4.6 | `JwtService.cs:40` | O claim `usuarioId` duplica `sub`. |
| 4.7 | `JwtService.cs:60` | `ExpiresIn` é recalculado com um novo `DateTime.UtcNow` e fica alguns milissegundos menor que o configurado. Use `expiresInSeconds` direto. |
| 4.8 | `ChamadoService.cs:84` | `OldStatusId = null!`: o operador `!` não tem sentido em um `int?`. Basta omitir a propriedade. |
| 4.9 | `ChamadoService.cs:16` | `.Where(c => !c.IsDeleted)` é redundante com o `HasQueryFilter` global (`AppDbContext.cs:42`). O mesmo vale para a linha 41. |
| 4.10 | `ChamadoService.cs:17-20` | Quatro `Include` carregam Prioridade, Status, Usuário e Setor, que **não são usados** no DTO: são JOINs desperdiçados. |
| 4.11 | `AppDbContext.cs:23,25,26` | Comentários `// :contentReference[oaicite:0]{index=0}` são **lixo de copiar e colar** de um assistente de IA. Remova. |
| 4.12 | `Program.cs:68-69, 80-81, 112-114` | Cabeçalhos de seção vazios (`// Dependency Injection`, `// JWT Authentication`, `// Middleware pipeline`) seguidos de linhas em branco. |
| 4.13 | `Models/Prioridade.cs:7` | `Nivel` repete `Id` (1..4). Defina qual dos dois é a fonte de ordenação. |
| 4.14 | Números mágicos | `StatusId = 1` (`ChamadoService.cs:74`), `statusId == 4 \|\| 5` (`:103`), `TipoUsuario = 1` (`AuthService.cs:30`). Use `enum`s (`StatusChamadoId`, `TipoUsuario`). |
| 4.15 | `ChamadoService.UpdateStatusAsync` | Regras ambíguas: reabrir um chamado não limpa `DataFechamento`; mudar de *Resolvido* para *Fechado* sobrescreve a data; o status atual pode ser "trocado" por ele mesmo e gera histórico vazio; não há máquina de estados (vale ir de *Fechado* para *Em Aberto*?). |
| 4.16 | `ChamadosController.cs:45-47` | `userId` é tratado como opcional (`int?`) num endpoint `[Authorize]`, onde ele sempre existe. |
| 4.17 | `Script Banco/Script.sql` | **Schema legado e obsoleto** (Prioridade `bit`, Senha `varchar(50)` em texto puro). Ele começa com `USE [master]`, ou seja, **cria tabelas no banco de sistema `master`**. Remova o arquivo. |
| 4.18 | `Properties/PublishProfiles/` | Há 4 perfis de publicação, 3 deles do nome antigo (`ChamadosAPITickets`). Os `.pubxml.user` ainda citam `SistemaChamadosAPI.Data.AppDbContext`, um namespace que não existe mais. |

### Usings não utilizados
- `AuthController.cs`: `GlideskAPI.Data`, `GlideskAPI.Models`, `Microsoft.AspNetCore.Identity`, `Microsoft.Extensions.Configuration`, `Microsoft.IdentityModel.Tokens`, `System`, `System.IdentityModel.Tokens.Jwt`, `System.Security.Claims`, `System.Text`.
- `SetoresController.cs`: `System.Xml`.
- `IAuthService.cs`: `GlideskAPI.Data`, `Microsoft.AspNetCore.Identity`.
- `IJwtService.cs`: `GlideskAPI.Interfaces` (importa o próprio namespace).
- Vários `using System;` / `System.Collections.Generic` redundantes com `ImplicitUsings`.

---

## 5. 🟡 Padrões de design e de mercado

| # | Local | Problema / recomendação |
|---|-------|-------------------------|
| 5.1 | `SetoresController` | **Inconsistência arquitetural:** acessa o `AppDbContext` diretamente, enquanto Chamados e Auth usam Service + Interface. Crie `ISetorService`/`SetorService`. |
| 5.2 | `SetoresController` | Retorna a **entidade** `Setor` (com a coleção `Categorias`) em vez de um DTO de resposta. Isso acopla o contrato ao banco e traz risco de ciclo de serialização se houver `Include`. |
| 5.3 | `SetoresController` | Há `try/catch` repetido em cada action. Substitua por um handler global (`IExceptionHandler` + `AddProblemDetails()`, RFC 7807). `if (dto == null)` é redundante com `[ApiController]`. |
| 5.4 | `AuthService` / `IAuthService` / `AuthController` | Usa **chamadas síncronas ao banco** (`Any`, `SingleOrDefault`, `SaveChanges`) numa API web, o que bloqueia threads. Torne tudo `async`/`await`, como no `ChamadoService`. |
| 5.5 | Serviços | Usar **exceções como controle de fluxo** (`throw new Exception`, `UnauthorizedAccessException`, `ArgumentException`) mistura camadas. Use exceções de domínio próprias (`NotFoundException`, `ConflictException`) mapeadas no handler, ou um *Result pattern*. |
| 5.6 | `JwtService` + `Program.cs` | A configuração JWT é lida duas vezes, via string mágica e `IConfiguration`. Use o **Options pattern**: `JwtSettings` + `services.AddOptions<JwtSettings>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`. Isso também resolve 2.1 e 2.2, falhando já na inicialização. |
| 5.7 | `GetAllAsync` × `GetByIdAsync` | Mapeamento duplicado e inconsistente: um materializa e mapeia em memória, o outro projeta no SQL. Centralize a projeção (expressão estática, método de extensão ou AutoMapper/Mapster). Use `AsNoTracking()` nas leituras. |
| 5.8 | `GetAllAsync` | Não tem **paginação** nem filtros (status, setor, usuário). O usuário comum deveria ver só os próprios chamados. |
| 5.9 | `ChamadoResponseDTO` | Devolve só IDs (`StatusId`, `PrioridadeId`...), e o app precisa de chamadas extras para os nomes. Inclua `StatusNome`, `PrioridadeNome` e `SetorNome`. |
| 5.10 | `CreateAsync` | Usa **dois `SaveChanges`** sem transação; se o segundo falhar, o chamado fica sem histórico. Adicione o histórico pela navegação (`chamado.Historicos.Add(...)`) e salve uma única vez. |
| 5.11 | Rota `PUT /api/chamados/{id}/status/{statusId}` | Não segue o REST: o novo estado vai na URL. Prefira `PATCH /api/chamados/{id}/status` com o corpo `{ "statusId": 2, "comentario": "..." }`. |
| 5.12 | `AuthController.Register` | `Created("", ...)` com Location vazio. Use `Created($"/api/usuarios/{id}", ...)` ou `201` com um DTO tipado. |
| 5.13 | Actions | `IActionResult` sem tipo. Use `ActionResult<T>` / `[ProducesResponseType]` para o Swagger documentar os contratos. |
| 5.14 | DTOs | Use `record` com `required` (ou `= string.Empty`) para eliminar os 12 avisos CS8618. Validação com DataAnnotations ou FluentValidation. |
| 5.15 | `GlideskAPI.csproj:12` | `Microsoft.AspNetCore.Authentication.JwtBearer` **7.0.19** num projeto **net9.0**. Alinhe com a versão 9.0.x do framework, para evitar conflitos de `Microsoft.IdentityModel.*` com o `Microsoft.Data.SqlClient`. |
| 5.16 | `AppDbContext` | Não configura `HasMaxLength` nem `IsRequired`. Migrations geradas criariam `nvarchar(max)`, divergindo do script (`varchar(n)`). Mova a configuração para classes `IEntityTypeConfiguration<T>` + `ApplyConfigurationsFromAssembly`. |
| 5.17 | `AppDbContext` | Há um filtro global em `Chamado`, mas `ChamadoHistorico` e `Anexo` têm navegação **obrigatória** para ele. O EF emite o aviso 10622 (resultados inesperados ao consultar o histórico de chamados excluídos). |
| 5.18 | Testes | **Não existe nenhum projeto de testes.** Sugestão: xUnit + `WebApplicationFactory` + Testcontainers/SQLite para os serviços e endpoints. |
| 5.19 | Observabilidade | Nenhum `ILogger` é usado; não há health check (`/health`) nem logging estruturado. |
| 5.20 | CI | Não há pipeline (GitHub Actions) de build e teste. |

### Nomenclatura e consistência
- Solução `GliDeskAPI.sln`, projeto `GlideskAPI`, README "Glidesk": três grafias diferentes. Padronize.
- Mistura de português e inglês nos membros (`Chamado`, `DataAbertura` × `CreatedAt`, `IsDeleted`, `OldStatusId`). Escolha um idioma para o domínio.
- `TokensRevogados` é uma classe no plural (convenção: `TokenRevogado`).
- O sufixo `DTO` em maiúsculas foge da convenção .NET (`Dto`, por exemplo `ChamadoCriacaoDto`).
- `SetoresController.cs` tem indentação diferente dos demais (namespace e classe no mesmo nível).

---

## 6. 🟡 Scripts SQL (`Script Banco/`)

- `Script.sql`: legado, executa em `master` (ver 4.17). **Remova.**
- `NovoBanco.sql`:
  - O comentário diz `schema: SistemaChamados`, o nome antigo do projeto.
  - Não é idempotente (sem `IF NOT EXISTS` / `CREATE OR ALTER`) e não cria nem seleciona o banco.
  - `IX_Usuarios_Email` é redundante: a constraint `UQ_Usuarios_Email` já cria um índice único.
  - As colunas anuláveis divergem dos modelos C# (ver 2.9).
  - Seeds com `IDENTITY` não garantem os IDs 1..5 dos quais o código depende (`StatusId = 1`, `4`, `5`). Use `SET IDENTITY_INSERT ON` com IDs explícitos ou, melhor, **gere o schema por migrations do EF** e elimine o script manual.
  - Faltam índices para os filtros comuns: `Chamados(SetorId)` e `Chamados(IsDeleted, StatusId)`.

---

## 7. 🔵 `.gitignore` e configuração

- Não use `.gitignore` escrito à mão; parta do modelo oficial (`dotnet new gitignore`).
- **Não ignore `appsettings.json`**: ele é a configuração base e precisa ir para o repositório (sem segredos). Ignore só `appsettings.*.local.json` ou use **User Secrets** (o `UserSecretsId` já existe no `.csproj`) e variáveis de ambiente/Key Vault em produção.
- Adicione `**/PublishProfiles/*.pubxml.user`, `**/Properties/ServiceDependencies/` e `*.pubxml` se os perfis não forem compartilhados.
- `launchSettings.json` só tem um perfil `http`, mas a API chama `UseHttpsRedirection()`. Em desenvolvimento isso gera o aviso "Failed to determine the https port". Adicione um perfil `https`.

---

## 8. 📄 README.md

| # | Problema |
|---|----------|
| 8.1 | O badge e o texto dizem **.NET 8**, mas o projeto usa **.NET 9** (`net9.0`). |
| 8.2 | O índice aponta para **"Mockup da Interface"**, seção removida no commit `e153cf2`: link quebrado. Restaram dois `---` seguidos no lugar dela (linhas 56-59). |
| 8.3 | O diagrama de arquitetura e a árvore de diretórios **não estão em bloco de código** (` ``` `), então o Markdown colapsa as linhas e o desenho sai quebrado no GitHub. |
| 8.4 | A estrutura cita `GlideskAPI/README.md`, que **não existe**, e omite `Services/`, `Interfaces/` e `Script Banco/`. |
| 8.5 | Afirma que o "Mobile acompanha tudo em tempo real", mas não há SignalR nem push. Afirma "Seeds (Status, Prioridade)" como concluído, mas sem migrations eles não são aplicados (2.10). Lista "anexos" e "categorias" como funcionalidades, mas não há endpoints (4.4). |
| 8.6 | Menciona Retrofit e Material Design, mas o app mobile não está no repositório. Marque como "planejado" ou aponte para o repositório dele. |
| 8.7 | **Faltam seções essenciais:** pré-requisitos, como rodar localmente (`dotnet user-secrets set "Jwt:Secret" ...`, criação do banco), variáveis de configuração, lista de endpoints, como executar os testes e licença. |
| 8.8 | "Arquitetura escalável" e "Controllers RESTful" são afirmações que o código atual ainda não sustenta (ver 5.1 e 5.11). |

---

## 9. Plano de ação sugerido (em ordem)

1. **Hoje:** trocar a senha do Azure SQL, remover os arquivos `.user` e os perfis de publicação do repositório e limpar o histórico (seção 1).
2. Adicionar o tratamento global de exceções com ProblemDetails e as exceções de domínio (2.3–2.8, 5.3, 5.5).
3. Corrigir a autorização: `[Authorize]` nas leituras e no POST de setores, `UsuarioId` vindo do token, policies por perfil (3.1–3.4).
4. Usar o Options pattern com `ValidateOnStart` para o JWT (2.1, 2.2, 5.6).
5. Validar os DTOs (3.5, 5.14) e as FKs antes de salvar (2.7).
6. Gerar migrations do EF, alinhar a nulabilidade e remover `Script.sql` (2.9, 2.10, 6).
7. Remover o código morto e os pacotes não usados (seção 4).
8. Extrair o `SetorService`, adicionar paginação e DTOs ricos e tornar o `AuthService` assíncrono (seção 5).
9. Criar o projeto de testes e o CI.
10. Atualizar o README (seção 8).
