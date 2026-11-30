using Microsoft.IdentityModel.JsonWebTokens;
using MyCarManutecao.Exceptions;

namespace MyCarManutecao.Security;


public interface ICurrentUser
{
    Guid UserId { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var sub = accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return Guid.TryParse(sub, out var id) ? id : throw new AuthenticationFailedException("Usuário não autenticado.");
        }
    }

    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent
    {
        get
        {
            var ua = accessor.HttpContext?.Request.Headers.UserAgent.ToString();
            return string.IsNullOrWhiteSpace(ua) ? null : ua[..Math.Min(ua.Length, 512)];
        }
    }
}
