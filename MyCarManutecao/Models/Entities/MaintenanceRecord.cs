using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Models.Entities;

public class MaintenanceRecord : VehicleOwnedEntity
{
    public MaintenanceCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int Odometer { get; set; }
    public decimal LaborCost { get; set; }
    public string? Workshop { get; set; }
    public string? Notes { get; set; }

    public List<MaintenancePart> Parts { get; set; } = [];

    public decimal PartsCost => Parts.Sum(p => p.Total);
    public decimal TotalCost => LaborCost + PartsCost;
}

public class MaintenancePart
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid MaintenanceRecordId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Brand { get; set; }

    public decimal Total => Quantity * UnitPrice;
}
