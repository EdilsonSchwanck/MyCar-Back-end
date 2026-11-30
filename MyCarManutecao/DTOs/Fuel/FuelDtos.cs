using System.ComponentModel.DataAnnotations;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.Fuel;

public sealed record FuelRecordRequest(
    [Required, ReasonableDate] DateTime? Date,
    [Required, Range(0, 9_999_999)] int? Odometer,
    [Required, DecimalRange("0.001", "1000")] decimal? Liters,
    [Required, DecimalRange("0.001", "1000")] decimal? PricePerLiter,
    [Required] FuelType? FuelType,
    bool? FullTank,
    [StringLength(120)] string? Station);

public sealed record FuelRecordResponse(
    Guid Id,
    Guid VehicleId,
    DateTime Date,
    int Odometer,
    decimal Liters,
    decimal PricePerLiter,
    FuelType FuelType,
    bool FullTank,
    string? Station,
    decimal TotalCost);

public sealed record FuelStatsResponse(
    decimal TotalSpent,
    decimal TotalLiters,
    decimal SpentThisMonth,
    decimal? AverageConsumption,
    decimal? AveragePricePerLiter,
    decimal? CostPerKm);
