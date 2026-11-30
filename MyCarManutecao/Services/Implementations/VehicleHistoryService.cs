using MyCarManutecao.DTOs.History;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Services.Implementations;


public sealed class VehicleHistoryService(
    IVehicleOwnershipGuard guard,
    IMaintenanceRepository maintenances,
    IFuelRecordRepository fuelRecords,
    VehicleHistoryCalculator calculator) : IVehicleHistoryService
{
    public async Task<HistoryCostsResponse> GetCostsAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var maint = await maintenances.ListByVehicleAsync(vehicleId, ct);
        var fuel = await fuelRecords.ListByVehicleAsync(vehicleId, ct);
        return calculator.CalculateCosts(vehicleId, maint, fuel);
    }

    public async Task<HistoryStatsResponse> GetStatsAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var maint = await maintenances.ListByVehicleAsync(vehicleId, ct);
        var fuel = await fuelRecords.ListByVehicleAsync(vehicleId, ct);
        return calculator.CalculateStats(vehicleId, maint, fuel);
    }

    public async Task<CategorySpendingResponse> GetSpendingByCategoryAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var maint = await maintenances.ListByVehicleAsync(vehicleId, ct);
        return calculator.CalculateSpendingByCategory(vehicleId, maint);
    }
}
