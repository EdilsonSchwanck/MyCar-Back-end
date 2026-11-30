using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.Fuel;
using MyCarManutecao.DTOs.Vehicles;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;

[Route("api/vehicles")]
[Produces("application/json")]
[Tags("Veículos")]
public sealed class VehiclesController(IVehicleService vehicles, IVehicleInsightsService insights) : ApiControllerBase
{
   
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<VehicleResponse>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<VehicleResponse>>>> List(CancellationToken ct) =>
        Sucesso(await vehicles.ListAsync(ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApiResponse<VehicleResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<VehicleResponse>>> Get(Guid id, CancellationToken ct) =>
        Sucesso(await vehicles.GetAsync(id, ct));

  
    [HttpPost]
    [ProducesResponseType<ApiResponse<VehicleResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<VehicleResponse>>> Create(VehicleRequest request, CancellationToken ct)
    {
        var created = await vehicles.CreateAsync(request, ct);
        return Criado(nameof(Get), new { id = created.Id }, created, "Veículo cadastrado com sucesso.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<VehicleResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<VehicleResponse>>> Update(Guid id, VehicleRequest request, CancellationToken ct) =>
        Sucesso(await vehicles.UpdateAsync(id, request, ct), "Veículo atualizado com sucesso.");

  
    [HttpDelete("{id:guid}")]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await vehicles.DeleteAsync(id, ct);
        return SucessoSemObjeto("Veículo excluído com sucesso.");
    }

  
    [HttpGet("{id:guid}/health")]
    [ProducesResponseType<ApiResponse<VehicleHealthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<VehicleHealthResponse>>> Health(Guid id, CancellationToken ct) =>
        Sucesso(await insights.GetHealthAsync(id, ct));

  
    [HttpGet("{id:guid}/history-summary")]
    [ProducesResponseType<ApiResponse<VehicleHistorySummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<VehicleHistorySummaryResponse>>> HistorySummary(Guid id, CancellationToken ct) =>
        Sucesso(await insights.GetHistorySummaryAsync(id, ct));

   
    [HttpGet("{id:guid}/fuel-stats")]
    [ProducesResponseType<ApiResponse<FuelStatsResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FuelStatsResponse>>> FuelStats(Guid id, CancellationToken ct) =>
        Sucesso(await insights.GetFuelStatsAsync(id, ct));
}
