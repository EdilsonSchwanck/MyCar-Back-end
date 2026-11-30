using MyCarManutecao.DTOs.History;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Services.Implementations;


public sealed class VehicleHistoryCalculator
{
    public HistoryCostsResponse CalculateCosts(
        Guid vehicleId, IReadOnlyList<MaintenanceRecord> maintenances, IReadOnlyList<FuelRecord> fuel)
    {
        var totalMaintenance = maintenances.Sum(m => m.TotalCost);
        var totalFuel = fuel.Sum(f => f.TotalCost);
        var totalInvested = totalMaintenance + totalFuel;
        var km = CalculateOdometerRange(maintenances, fuel);

        return new HistoryCostsResponse(
            vehicleId,
            totalInvested,
            totalMaintenance,
            totalFuel,
            km.KmTracked,
            km.KmTracked > 0 ? Math.Round(totalInvested / km.KmTracked, 4) : null);
    }

    public HistoryStatsResponse CalculateStats(
        Guid vehicleId, IReadOnlyList<MaintenanceRecord> maintenances, IReadOnlyList<FuelRecord> fuel)
    {
        var km = CalculateOdometerRange(maintenances, fuel);
        var dates = maintenances.Select(m => m.Date).Concat(fuel.Select(f => f.Date)).ToList();

        return new HistoryStatsResponse(
            vehicleId,
            maintenances.Count,
            fuel.Count,
            km.First,
            km.Last,
            km.KmTracked,
            dates.Count > 0 ? dates.Min() : null);
    }

    public CategorySpendingResponse CalculateSpendingByCategory(
        Guid vehicleId, IReadOnlyList<MaintenanceRecord> maintenances)
    {
        var total = maintenances.Sum(m => m.TotalCost);
        var grouped = maintenances.ToLookup(m => m.Category);

        var items = Enum.GetValues<MaintenanceCategory>()
            .Select(category =>
            {
                var records = grouped[category].ToList();
                var spent = records.Sum(m => m.TotalCost);
                var percentage = total > 0 ? Math.Round(spent / total * 100, 2) : 0;
                return new CategorySpendingItem(category, spent, records.Count, percentage);
            })
            .OrderByDescending(i => i.Total)
            .ThenBy(i => i.Category)
            .ToList();

        return new CategorySpendingResponse(vehicleId, total, items);
    }

    
    public OdometerRange CalculateOdometerRange(
        IReadOnlyList<MaintenanceRecord> maintenances, IReadOnlyList<FuelRecord> fuel)
    {
        var odometers = maintenances.Select(m => m.Odometer).Concat(fuel.Select(f => f.Odometer)).ToList();
        if (odometers.Count == 0) return new OdometerRange(null, null, 0);

        var first = odometers.Min();
        var last = odometers.Max();
        return new OdometerRange(first, last, last - first);
    }
}

public readonly record struct OdometerRange(int? First, int? Last, int KmTracked);
