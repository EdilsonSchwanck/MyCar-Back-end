using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;

namespace MyCarManutecao.Controllers;


[ApiController]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest, "application/json")]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized, "application/json")]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status500InternalServerError, "application/json")]
public abstract class ApiControllerBase : ControllerBase
{

    protected OkObjectResult Sucesso<T>(T objeto, string? mensagem = null) =>
        Ok(ApiResponse.Ok(objeto, mensagem));

 
    protected OkObjectResult SucessoSemObjeto(string mensagem) =>
        Ok(ApiResponse.Ok(mensagem));

   
    protected CreatedAtActionResult Criado<T>(string actionName, object routeValues, T objeto, string mensagem) =>
        CreatedAtAction(actionName, routeValues, ApiResponse.Ok(objeto, mensagem));
}
