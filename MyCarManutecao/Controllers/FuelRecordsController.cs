using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.Fuel;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;

[Route("api")]
[Produces("application/json")]
[Tags("Combustível")]
public sealed class FuelRecordsController(IFuelRecordService service) : ApiControllerBase
{
    [HttpGet("vehicles/{vehicleId:guid}/fuel-records")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<FuelRecordResponse>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FuelRecordResponse>>>> List(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.ListAsync(vehicleId, ct));

    [HttpPost("vehicles/{vehicleId:guid}/fuel-records")]
    [ProducesResponseType<ApiResponse<FuelRecordResponse>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<FuelRecordResponse>>> Create(Guid vehicleId, FuelRecordRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(vehicleId, request, ct);
        return Criado(nameof(Get), new { id = created.Id }, created, "Abastecimento cadastrado com sucesso.");
    }

    [HttpGet("fuel-records/{id:guid}")]
    [ProducesResponseType<ApiResponse<FuelRecordResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FuelRecordResponse>>> Get(Guid id, CancellationToken ct) =>
        Sucesso(await service.GetAsync(id, ct));

    [HttpPut("fuel-records/{id:guid}")]
    [ProducesResponseType<ApiResponse<FuelRecordResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<FuelRecordResponse>>> Update(Guid id, FuelRecordRequest request, CancellationToken ct) =>
        Sucesso(await service.UpdateAsync(id, request, ct), "Abastecimento atualizado com sucesso.");

    [HttpDelete("fuel-records/{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return SucessoSemObjeto("Abastecimento excluído com sucesso.");
    }
}
