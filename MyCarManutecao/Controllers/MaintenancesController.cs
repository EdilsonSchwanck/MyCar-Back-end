using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.Maintenances;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;

[Route("api")]
[Produces("application/json")]
[Tags("Manutenções")]
public sealed class MaintenancesController(IMaintenanceService service) : ApiControllerBase
{
    [HttpGet("vehicles/{vehicleId:guid}/maintenances")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<MaintenanceResponse>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MaintenanceResponse>>>> List(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.ListAsync(vehicleId, ct));

    [HttpPost("vehicles/{vehicleId:guid}/maintenances")]
    [ProducesResponseType<ApiResponse<MaintenanceResponse>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<MaintenanceResponse>>> Create(Guid vehicleId, MaintenanceRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(vehicleId, request, ct);
        return Criado(nameof(Get), new { id = created.Id }, created, "Manutenção cadastrada com sucesso.");
    }

    [HttpGet("maintenances/{id:guid}")]
    [ProducesResponseType<ApiResponse<MaintenanceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MaintenanceResponse>>> Get(Guid id, CancellationToken ct) =>
        Sucesso(await service.GetAsync(id, ct));

    [HttpPut("maintenances/{id:guid}")]
    [ProducesResponseType<ApiResponse<MaintenanceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MaintenanceResponse>>> Update(Guid id, MaintenanceRequest request, CancellationToken ct) =>
        Sucesso(await service.UpdateAsync(id, request, ct), "Manutenção atualizada com sucesso.");

    [HttpDelete("maintenances/{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return SucessoSemObjeto("Manutenção excluída com sucesso.");
    }
}
