using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MyCarManutecao.DTOs.Common;

namespace MyCarManutecao.Security;

/// <summary>Libera o endpoint para quem entrou com senha temporária e ainda precisa trocá-la.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowWhenPasswordChangeRequiredAttribute : Attribute;


public sealed class PasswordChangeRequiredFilter : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!context.HttpContext.User.HasClaim(JwtTokenService.PasswordChangeRequiredClaim, "true"))
        {
            return;
        }

        var metadata = context.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<AllowWhenPasswordChangeRequiredAttribute>().Any() ||
            metadata.OfType<IAllowAnonymous>().Any())
        {
            return;
        }

        context.Result = new ObjectResult(
            ApiResponse.Falha("Você entrou com uma senha temporária. Cadastre uma nova senha para continuar."))
        {
            StatusCode = StatusCodes.Status403Forbidden,
        };
    }
}
