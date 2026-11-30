using System.ComponentModel.DataAnnotations;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.Maintenances;

public sealed record MaintenancePartRequest(
    [Required, StringLength(120, MinimumLength = 1)] string Name,
    [Required, Range(1, 10_000)] int? Quantity,
    [Required, DecimalRange("0", "9999999")] decimal? UnitPrice,
    [StringLength(60)] string? Brand);

public sealed record MaintenanceRequest(
    [Required] MaintenanceCategory? Category,
    [Required, StringLength(120, MinimumLength = 1)] string Title,
    [Required, ReasonableDate] DateTime? Date,
    [Required, Range(0, 9_999_999)] int? Odometer,
    [DecimalRange("0", "9999999")] decimal? LaborCost,
    [MaxLength(50)] List<MaintenancePartRequest>? Parts,
    [StringLength(120)] string? Workshop,
    [StringLength(2000)] string? Notes);

public sealed record MaintenancePartResponse(string Name, int Quantity, decimal UnitPrice, decimal Total, string? Brand);

public sealed record MaintenanceResponse(
    Guid Id,
    Guid VehicleId,
    MaintenanceCategory Category,
    string Title,
    DateTime Date,
    int Odometer,
    decimal LaborCost,
    IReadOnlyList<MaintenancePartResponse> Parts,
    decimal PartsCost,
    decimal TotalCost,
    string? Workshop,
    string? Notes);
