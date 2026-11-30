namespace MyCarManutecao.Exceptions;


public abstract class AppException(string message, int statusCode, string title) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;
}

public sealed class NotFoundException(string message = "Recurso não encontrado.")
    : AppException(message, StatusCodes.Status404NotFound, "Não encontrado");

public sealed class ConflictException(string message)
    : AppException(message, StatusCodes.Status409Conflict, "Conflito");

public sealed class BusinessRuleException(string message)
    : AppException(message, StatusCodes.Status422UnprocessableEntity, "Regra de negócio violada");

public sealed class AuthenticationFailedException(string message = "Credenciais inválidas.")
    : AppException(message, StatusCodes.Status401Unauthorized, "Não autenticado");
