using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Models.Entities;

public class Vehicle : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public VehicleType Type { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Plate { get; set; } = string.Empty;
    public int CurrentOdometer { get; set; }
    public string? Color { get; set; }

    /// <summary>Foto de capa (exibida na lista de veículos). Null = sem fotos. Mantida pelo serviço de fotos.</summary>
    public Guid? CoverPhotoId { get; set; }

    public ICollection<MaintenanceRecord> Maintenances { get; set; } = [];
    public ICollection<FuelRecord> FuelRecords { get; set; } = [];
    public ICollection<Reminder> Reminders { get; set; } = [];
    public ICollection<VehicleDocument> Documents { get; set; } = [];
    public ICollection<VehiclePhoto> Photos { get; set; } = [];


    public void RegisterOdometer(int odometer)
    {
        if (odometer > CurrentOdometer)
        {
            CurrentOdometer = odometer;
        }
    }
}
