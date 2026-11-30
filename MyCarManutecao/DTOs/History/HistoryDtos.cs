using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.History;


public sealed record HistoryCostsResponse(
    Guid VehicleId,
    decimal TotalInvested,
    decimal TotalMaintenance,
    decimal TotalFuel,
    int KmTracked,
    decimal? CostPerKm);


public sealed record HistoryStatsResponse(
    Guid VehicleId,
    int MaintenanceCount,
    int FuelRecordCount,
    int? FirstOdometer,
    int? LastOdometer,
    int KmTracked,
    DateTime? Since);


public sealed record CategorySpendingItem(
    MaintenanceCategory Category,
    decimal Total,
    int Count,
    decimal Percentage);


public sealed record CategorySpendingResponse(
    Guid VehicleId,
    decimal TotalMaintenance,
    IReadOnlyList<CategorySpendingItem> Items);
