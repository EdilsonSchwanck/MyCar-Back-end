using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.Notifications;
using MyCarManutecao.Services.Notifications;

namespace MyCarManutecao.Controllers;


[Route("api/notifications")]
[Produces("application/json")]
[Tags("Notificações")]
public sealed class NotificationsController(INotificationService service) : ApiControllerBase
{
    
    [HttpGet]
    [ProducesResponseType<ApiResponse<NotificationListResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<NotificationListResponse>>> List(
        [FromQuery(Name = "unread_only")] bool unreadOnly = false,
        [FromQuery, Range(1, 100)] int take = 50,
        CancellationToken ct = default) =>
        Sucesso(await service.ListAsync(unreadOnly, take, ct));

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> MarkAsRead(Guid id, CancellationToken ct)
    {
        await service.MarkAsReadAsync(id, ct);
        return SucessoSemObjeto("Notificação marcada como lida.");
    }

    [HttpPost("read-all")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> MarkAllAsRead(CancellationToken ct)
    {
        await service.MarkAllAsReadAsync(ct);
        return SucessoSemObjeto("Todas as notificações foram marcadas como lidas.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return SucessoSemObjeto("Notificação excluída com sucesso.");
    }

    /// <summary>Registra o token FCM do aparelho para receber push.</summary>
    /// <remarks>Chame após o login e sempre que o Firebase renovar o token (onTokenRefresh).</remarks>
    [HttpPost("devices")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> RegisterDevice(RegisterDeviceRequest request, CancellationToken ct)
    {
        await service.RegisterDeviceAsync(request, ct);
        return SucessoSemObjeto("Aparelho registrado para notificações.");
    }

 
    [HttpPost("devices/unregister")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> UnregisterDevice(RegisterDeviceRequest request, CancellationToken ct)
    {
        await service.UnregisterDeviceAsync(request.Token, ct);
        return SucessoSemObjeto("Aparelho removido das notificações.");
    }

 
    [HttpPost("test")]
    [ProducesResponseType<ApiResponse<TestPushResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<TestPushResponse>>> SendTest(CancellationToken ct)
    {
        var result = await service.SendTestPushAsync(ct);
        return Sucesso(result, result.Sent > 0
            ? $"Push de teste enviado para {result.Sent} aparelho(s)."
            : "Nenhum token válido: os aparelhos foram removidos. Registre o token de novo pelo app.");
    }
}
