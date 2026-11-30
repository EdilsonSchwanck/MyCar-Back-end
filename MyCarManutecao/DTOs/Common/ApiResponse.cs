namespace MyCarManutecao.DTOs.Common;


public sealed record ApiResponse<T>(bool Sucesso, string? Mensagem, T? Objeto);

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T objeto, string? mensagem = null) => new(true, mensagem, objeto);

    public static ApiResponse<object> Ok(string mensagem) => new(true, mensagem, null);

    public static ApiResponse<object> Falha(string mensagem, object? objeto = null) => new(false, mensagem, objeto);
}
