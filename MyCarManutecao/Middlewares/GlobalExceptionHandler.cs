using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Exceptions;
using Npgsql;

namespace MyCarManutecao.Middlewares;


public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, mensagem) = exception switch
        {
            AppException app => (app.StatusCode, app.Message),

            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "O registro já existe."),

            DbUpdateConcurrencyException =>
                (StatusCodes.Status409Conflict, "O registro foi alterado por outra operação. Tente novamente."),

            BadHttpRequestException bad =>
                (bad.StatusCode, "Requisição inválida."),

            OperationCanceledException when context.RequestAborted.IsCancellationRequested =>
                (499, "A requisição foi cancelada pelo cliente."),

            _ => (StatusCodes.Status500InternalServerError,
                  "Ocorreu um erro inesperado. Tente novamente mais tarde."),
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Erro não tratado em {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogDebug("Erro de negócio {Status}: {Message}", status, exception.Message);
        }

        if (context.RequestAborted.IsCancellationRequested) return true; // cliente já desconectou

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(ApiResponse.Falha(mensagem), ct);
        return true;
    }
}
