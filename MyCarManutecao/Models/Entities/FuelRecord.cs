using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Models.Entities;

public class FuelRecord : VehicleOwnedEntity
{
    public DateTime Date { get; set; }
    public int Odometer { get; set; }
    public decimal Liters { get; set; }
    public decimal PricePerLiter { get; set; }
    public FuelType FuelType { get; set; }
    public bool FullTank { get; set; } = true;
    public string? Station { get; set; }

    public decimal TotalCost => Math.Round(Liters * PricePerLiter, 2);
}
