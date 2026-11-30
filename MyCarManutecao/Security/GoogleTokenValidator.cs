using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Options;

namespace MyCarManutecao.Security;

public sealed record GoogleUserInfo(string Subject, string Email, bool EmailVerified, string? Name, string? Picture);

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo> ValidateAsync(string idToken, CancellationToken ct = default);
}


public sealed class GoogleTokenValidator(
    IOptions<GoogleAuthOptions> options,
    ILogger<GoogleTokenValidator> logger) : IGoogleTokenValidator
{
    public async Task<GoogleUserInfo> ValidateAsync(string idToken, CancellationToken ct = default)
    {
        var clientIds = options.Value.ClientIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToArray();
        if (clientIds.Length == 0)
        {
            logger.LogError("Login com Google chamado, mas Authentication:Google:ClientIds não está configurado.");
            throw new BusinessRuleException("Login com Google não está disponível no momento.");
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = clientIds,
                IssuedAtClockTolerance = TimeSpan.FromMinutes(1),
                ExpirationTimeClockTolerance = TimeSpan.FromMinutes(1),
            });

            return new GoogleUserInfo(payload.Subject, payload.Email, payload.EmailVerified, payload.Name, payload.Picture);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning("ID token do Google rejeitado: {Reason}", ex.Message);
            throw new AuthenticationFailedException("Token do Google inválido.");
        }
    }
}
