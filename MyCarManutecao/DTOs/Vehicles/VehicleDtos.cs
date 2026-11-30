using System.ComponentModel.DataAnnotations;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.Vehicles;

public sealed record VehicleRequest(
    [Required] VehicleType? Type,
    [Required, StringLength(60, MinimumLength = 1)] string Brand,
    [Required, StringLength(80, MinimumLength = 1)] string Model,
    [Required, Range(1900, 2100)] int? Year,
    [Required, BrazilianPlate] string Plate,
    [Required, Range(0, 9_999_999)] int? CurrentOdometer,
    [StringLength(40)] string? Color);

public sealed record VehicleResponse(
    Guid Id,
    VehicleType Type,
    string Brand,
    string Model,
    int Year,
    string Plate,
    int CurrentOdometer,
    string? Color,
    bool IsOnline,
    DateTime UpdatedAt,
    string? PhotoUrl);

public sealed record HealthItemResponse(HealthComponent Component, double Score);

public sealed record VehicleHealthResponse(Guid VehicleId, IReadOnlyList<HealthItemResponse> Items);


public sealed record VehicleHistorySummaryResponse(
    Guid VehicleId,
    decimal TotalMaintenance,
    decimal TotalFuel,
    decimal TotalSpent,
    int MaintenanceCount,
    int FuelRecordCount,
    int? FirstOdometer,
    int? LastOdometer,
    int KmTracked,
    decimal? CostPerKm,
    DateTime? Since,
    IReadOnlyDictionary<string, decimal> SpentByCategory);
