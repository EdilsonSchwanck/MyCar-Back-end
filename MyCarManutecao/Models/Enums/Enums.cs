namespace MyCarManutecao.Models.Enums;

// Os nomes dos enums são serializados em camelCase ("oilChange", "gasoline")
// para casar com o contrato do app Flutter.

public enum VehicleType { Car, Motorcycle }

public enum MaintenanceCategory { Revision, OilChange, Tires, Brakes, Parts, Other }

public enum FuelType { Gasoline, Ethanol, Diesel, Gnv }

public enum ReminderType { Revision, OilChange, Tires, Brakes, Documents, Insurance, Other }

public enum HealthComponent { Engine, Battery, Tires, Brakes }

public enum AuthProvider { Local, Google }

public enum ReminderStatus { Overdue, DueSoon, Upcoming, Done }

/// <summary>Qual critério vence primeiro: a data ou a quilometragem.</summary>
public enum ReminderDueBy { Date, Km }

public enum NotificationType { MaintenanceDueSoon, MaintenanceOverdue }

public enum DevicePlatform { Android, Ios, Web }

/// <summary>Posição da câmera em relação ao veículo (guia de captura no app).</summary>
public enum VehiclePhotoAngle
{
    Front, FrontRight, Right, RearRight, Rear, RearLeft, Left, FrontLeft,
    Top, Interior, Engine, Other,
}
