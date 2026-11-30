using MyCarManutecao.DTOs.Fuel;
using MyCarManutecao.DTOs.Vehicles;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Services.Implementations;


public sealed class VehicleInsightsService(
    IVehicleOwnershipGuard guard,
    IMaintenanceRepository maintenances,
    IFuelRecordRepository fuelRecords,
    VehicleHealthCalculator healthCalculator,
    FuelStatsCalculator fuelStatsCalculator,
    TimeProvider clock) : IVehicleInsightsService
{
    public async Task<VehicleHealthResponse> GetHealthAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var history = await maintenances.ListByVehicleAsync(vehicleId, ct);
        var items = healthCalculator.Calculate(vehicle, history, clock.GetLocalNow().DateTime);
        return new VehicleHealthResponse(vehicle.Id, items);
    }

    public async Task<FuelStatsResponse> GetFuelStatsAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var records = await fuelRecords.ListByVehicleAsync(vehicleId, ct);
        return fuelStatsCalculator.Calculate(records, clock.GetLocalNow().DateTime);
    }

    public async Task<VehicleHistorySummaryResponse> GetHistorySummaryAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var maint = await maintenances.ListByVehicleAsync(vehicleId, ct);
        var fuel = await fuelRecords.ListByVehicleAsync(vehicleId, ct);

        var totalMaintenance = maint.Sum(m => m.TotalCost);
        var totalFuel = fuel.Sum(f => f.TotalCost);
        var totalSpent = totalMaintenance + totalFuel;

        var odometers = maint.Select(m => m.Odometer).Concat(fuel.Select(f => f.Odometer)).ToList();
        int? first = odometers.Count > 0 ? odometers.Min() : null;
        int? last = odometers.Count > 0 ? odometers.Max() : null;
        var kmTracked = (last ?? 0) - (first ?? 0);

        var dates = maint.Select(m => m.Date).Concat(fuel.Select(f => f.Date)).ToList();

        var byCategory = maint
            .GroupBy(m => m.Category)
            .Select(g => new { Category = g.Key, Total = g.Sum(m => m.TotalCost) })
            .OrderByDescending(x => x.Total)
            .ToDictionary(x => JsonEnumName(x.Category), x => x.Total);

        return new VehicleHistorySummaryResponse(
            vehicleId,
            totalMaintenance,
            totalFuel,
            totalSpent,
            maint.Count,
            fuel.Count,
            first,
            last,
            kmTracked,
            kmTracked > 0 ? Math.Round(totalSpent / kmTracked, 4) : null,
            dates.Count > 0 ? dates.Min() : null,
            byCategory);
    }

    private static string JsonEnumName(MaintenanceCategory c) =>
        System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(c.ToString());
}


public sealed class FuelStatsCalculator
{
    public FuelStatsResponse Calculate(IReadOnlyList<FuelRecord> records, DateTime now)
    {
        if (records.Count == 0) return new FuelStatsResponse(0, 0, 0, null, null, null);

        var byOdometer = records.OrderBy(r => r.Odometer).ToList();
        var totalSpent = records.Sum(r => r.TotalCost);
        var totalLiters = records.Sum(r => r.Liters);
        var spentThisMonth = records
            .Where(r => r.Date.Year == now.Year && r.Date.Month == now.Month)
            .Sum(r => r.TotalCost);

        decimal? consumption = null, costPerKm = null;
        if (byOdometer.Count >= 2)
        {
            var km = byOdometer[^1].Odometer - byOdometer[0].Odometer;
            var liters = byOdometer.Skip(1).Sum(r => r.Liters);
            var cost = byOdometer.Skip(1).Sum(r => r.TotalCost);
            if (km > 0 && liters > 0)
            {
                consumption = Math.Round(km / liters, 2);
                costPerKm = Math.Round(cost / km, 4);
            }
        }

        return new FuelStatsResponse(
            totalSpent,
            totalLiters,
            spentThisMonth,
            consumption,
            totalLiters > 0 ? Math.Round(totalSpent / totalLiters, 3) : null,
            costPerKm);
    }
}


public sealed class VehicleHealthCalculator
{
    private const double UnknownScore = 0.5;

    private sealed record Rule(
        HealthComponent Component,
        int IntervalKm,
        int IntervalDays,
        Func<MaintenanceRecord, bool> Matches);

    private static bool HasPart(MaintenanceRecord m, params string[] keywords) =>
        m.Parts.Any(p => keywords.Any(k => p.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))
        || keywords.Any(k => m.Title.Contains(k, StringComparison.OrdinalIgnoreCase));

    private static readonly Rule[] Rules =
    [
        new(HealthComponent.Engine, 10_000, 365,
            m => m.Category is MaintenanceCategory.OilChange or MaintenanceCategory.Revision),
        new(HealthComponent.Battery, int.MaxValue, 3 * 365,
            m => HasPart(m, "bateria", "battery")),
        new(HealthComponent.Tires, 40_000, 5 * 365,
            m => m.Category == MaintenanceCategory.Tires),
        new(HealthComponent.Brakes, 30_000, 2 * 365,
            m => m.Category == MaintenanceCategory.Brakes || HasPart(m, "pastilha", "freio", "disco")),
    ];

    public IReadOnlyList<HealthItemResponse> Calculate(
        Vehicle vehicle, IReadOnlyList<MaintenanceRecord> history, DateTime now)
    {
        return Rules.Select(rule =>
        {
            var last = history
                .Where(rule.Matches)
                .OrderByDescending(m => m.Date)
                .ThenByDescending(m => m.Odometer)
                .FirstOrDefault();

            if (last is null) return new HealthItemResponse(rule.Component, UnknownScore);

            var kmRatio = rule.IntervalKm == int.MaxValue
                ? 0
                : Math.Max(0, vehicle.CurrentOdometer - last.Odometer) / (double)rule.IntervalKm;
            var dayRatio = Math.Max(0, (now - last.Date).TotalDays) / rule.IntervalDays;

            var score = Math.Clamp(1 - Math.Max(kmRatio, dayRatio), 0, 1);
            return new HealthItemResponse(rule.Component, Math.Round(score, 2));
        }).ToList();
    }
}
