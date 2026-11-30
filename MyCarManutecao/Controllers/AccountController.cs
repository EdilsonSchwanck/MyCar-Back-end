using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Auth;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;

[Route("api/account")]
[Produces("application/json")]
[Tags("Conta")]
public sealed class AccountController(IAccountService account) : ApiControllerBase
{
    [HttpGet("me")]
    [AllowWhenPasswordChangeRequired]
    [ProducesResponseType<ApiResponse<UserResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Me(CancellationToken ct) =>
        Sucesso(await account.GetMeAsync(ct));

    [HttpDelete("me")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> DeleteMe(CancellationToken ct)
    {
        await account.DeleteMeAsync(ct);
        return SucessoSemObjeto("Conta excluída com sucesso.");
    }
}
