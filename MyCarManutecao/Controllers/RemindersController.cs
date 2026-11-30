using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.Reminders;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;


[Route("api")]
[Produces("application/json")]
[Tags("Lembretes")]
public sealed class RemindersController(IReminderService service) : ApiControllerBase
{
    [HttpGet("vehicles/{vehicleId:guid}/reminders")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ReminderResponse>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ReminderResponse>>>> List(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.ListAsync(vehicleId, ct));

    [HttpPost("vehicles/{vehicleId:guid}/reminders")]
    [ProducesResponseType<ApiResponse<ReminderResponse>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ReminderResponse>>> Create(Guid vehicleId, ReminderRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(vehicleId, request, ct);
        return Criado(nameof(Get), new { id = created.Id }, created, "Lembrete cadastrado com sucesso.");
    }

    [HttpGet("reminders/{id:guid}")]
    [ProducesResponseType<ApiResponse<ReminderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ReminderResponse>>> Get(Guid id, CancellationToken ct) =>
        Sucesso(await service.GetAsync(id, ct));

    [HttpPut("reminders/{id:guid}")]
    [ProducesResponseType<ApiResponse<ReminderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ReminderResponse>>> Update(Guid id, ReminderRequest request, CancellationToken ct) =>
        Sucesso(await service.UpdateAsync(id, request, ct), "Lembrete atualizado com sucesso.");


    [HttpGet("reminders/upcoming")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UpcomingReminderResponse>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UpcomingReminderResponse>>>> Upcoming(
        [FromQuery(Name = "only_alerts")] bool onlyAlerts = false, CancellationToken ct = default) =>
        Sucesso(await service.ListUpcomingAsync(onlyAlerts, ct));

  
    [HttpPost("reminders/{id:guid}/complete")]
    [ProducesResponseType<ApiResponse<ReminderResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ReminderResponse>>> Complete(
        Guid id, [FromBody] CompleteReminderRequest? request, CancellationToken ct) =>
        Sucesso(await service.CompleteAsync(id, request ?? new CompleteReminderRequest(null, null), ct),
            "Manutenção do lembrete registrada com sucesso.");


    [HttpPatch("reminders/{id:guid}/done")]
    [ProducesResponseType<ApiResponse<ReminderResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ReminderResponse>>> SetDone(Guid id, [FromQuery] bool value = true, CancellationToken ct = default) =>
        Sucesso(await service.SetDoneAsync(id, value, ct),
            value ? "Lembrete marcado como concluído." : "Lembrete reaberto.");

    [HttpDelete("reminders/{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return SucessoSemObjeto("Lembrete excluído com sucesso.");
    }
}
