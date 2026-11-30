using Microsoft.AspNetCore.Mvc;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.DTOs.History;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Controllers;


[Route("api/vehicles/{vehicleId:guid}/history")]
[Produces("application/json")]
[Tags("Histórico")]
public sealed class VehicleHistoryController(IVehicleHistoryService service) : ApiControllerBase
{
 
    [HttpGet("costs")]
    [ProducesResponseType<ApiResponse<HistoryCostsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<HistoryCostsResponse>>> Costs(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.GetCostsAsync(vehicleId, ct));


    [HttpGet("stats")]
    [ProducesResponseType<ApiResponse<HistoryStatsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<HistoryStatsResponse>>> Stats(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.GetStatsAsync(vehicleId, ct));

  
    [HttpGet("spending-by-category")]
    [ProducesResponseType<ApiResponse<CategorySpendingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CategorySpendingResponse>>> SpendingByCategory(Guid vehicleId, CancellationToken ct) =>
        Sucesso(await service.GetSpendingByCategoryAsync(vehicleId, ct));
}
