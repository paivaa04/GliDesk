namespace GlideskAPI.Exceptions;

/// <summary>
/// Exceção base para erros de regra de negócio. O <see cref="Middleware.GlobalExceptionHandler"/>
/// converte cada subclasse no status HTTP correspondente, em formato ProblemDetails (RFC 7807).
/// </summary>
public abstract class DomainException(int statusCode, string title, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

/// <summary>Dados de entrada inválidos ou referência a recurso inexistente (400).</summary>
public sealed class BadRequestException(string message)
    : DomainException(StatusCodes.Status400BadRequest, "Requisição inválida", message);

/// <summary>Credenciais inválidas ou usuário inativo (401).</summary>
public sealed class UnauthorizedException(string message)
    : DomainException(StatusCodes.Status401Unauthorized, "Não autorizado", message);

/// <summary>Usuário autenticado sem permissão sobre o recurso (403).</summary>
public sealed class ForbiddenException(string message)
    : DomainException(StatusCodes.Status403Forbidden, "Acesso negado", message);

/// <summary>Recurso não encontrado (404).</summary>
public sealed class NotFoundException(string message)
    : DomainException(StatusCodes.Status404NotFound, "Recurso não encontrado", message);

/// <summary>Conflito com o estado atual, como registro duplicado (409).</summary>
public sealed class ConflictException(string message)
    : DomainException(StatusCodes.Status409Conflict, "Conflito", message);
