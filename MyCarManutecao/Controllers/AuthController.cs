using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MyCarManutecao.DTOs.Auth;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Extensions;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;

[Route("api/auth")]
[Produces("application/json")]
[Tags("Autenticação")]
public sealed class AuthController(IAuthService auth) : ApiControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request, ct);
        return Created("/api/account/me", ApiResponse.Ok(result, "Conta criada com sucesso."));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginRequest request, CancellationToken ct) =>
        Sucesso(await auth.LoginAsync(request, ct), "Login realizado com sucesso.");

    [HttpPost("google")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Google(GoogleLoginRequest request, CancellationToken ct) =>
        Sucesso(await auth.LoginWithGoogleAsync(request, ct), "Login com Google realizado com sucesso.");

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(RefreshTokenRequest request, CancellationToken ct) =>
        Sucesso(await auth.RefreshAsync(request, ct), "Sessão renovada com sucesso.");

    [HttpPost("logout")]
    [AllowWhenPasswordChangeRequired]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> Logout(RefreshTokenRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return SucessoSemObjeto("Logout realizado com sucesso.");
    }

    [HttpPost("logout-all")]
    [AllowWhenPasswordChangeRequired]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> LogoutAll(CancellationToken ct)
    {
        await auth.LogoutAllAsync(ct);
        return SucessoSemObjeto("Todas as sessões foram encerradas.");
    }


    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.PasswordResetRateLimitPolicy)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status429TooManyRequests)]
    public ActionResult<ApiResponse<object>> ForgotPassword(ForgotPasswordRequest request)
    {
        auth.RequestPasswordReset(request);
        return Accepted(ApiResponse.Ok(
            "Se o e-mail estiver cadastrado, você receberá uma senha temporária em instantes. Verifique também a caixa de spam."));
    }

    [HttpPost("change-password")]
    [AllowWhenPasswordChangeRequired]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        Sucesso(await auth.ChangePasswordAsync(request, ct), "Senha alterada com sucesso.");
}
