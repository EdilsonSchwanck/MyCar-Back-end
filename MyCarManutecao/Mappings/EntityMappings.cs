using MyCarManutecao.DTOs.Auth;
using MyCarManutecao.DTOs.Documents;
using MyCarManutecao.DTOs.Fuel;
using MyCarManutecao.DTOs.Maintenances;
using MyCarManutecao.DTOs.Reminders;
using MyCarManutecao.DTOs.Vehicles;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;
using MyCarManutecao.Services.Implementations;

namespace MyCarManutecao.Mappings;


public static class EntityMappings
{
    // ---------- Usuário ----------
    public static UserResponse ToResponse(this User u) => new(
        u.Id, u.Name, u.Email, u.PictureUrl,
        HasPassword: u.PasswordHash is not null,
        GoogleLinked: u.GoogleSubject is not null,
        u.CreatedAt,
        MustChangePassword: u.MustChangePassword);

    // ---------- Veículo ----------
    public static VehicleResponse ToResponse(this Vehicle v) => new(
        v.Id, v.Type, v.Brand, v.Model, v.Year, v.Plate, v.CurrentOdometer, v.Color,
        IsOnline: true, v.UpdatedAt,
    
        PhotoUrl: v.CoverPhotoId is { } coverId ? PhotoFileUrl(coverId) : null);

    // ---------- Fotos do veículo ----------
    public static string PhotoFileUrl(Guid photoId) => $"/api/vehicle-photos/{photoId}/file";

    public static VehiclePhotoResponse ToResponse(this VehiclePhoto p, Guid? coverPhotoId) => new(
        p.Id, p.VehicleId, p.Angle, p.AzimuthDegrees, p.ElevationDegrees, p.Sequence,
        IsCover: p.Id == coverPhotoId, p.ContentType, p.SizeBytes, PhotoFileUrl(p.Id), p.CreatedAt);

   
    public static double? DefaultAzimuth(VehiclePhotoAngle angle) => angle switch
    {
        VehiclePhotoAngle.Front => 0,
        VehiclePhotoAngle.FrontRight => 45,
        VehiclePhotoAngle.Right => 90,
        VehiclePhotoAngle.RearRight => 135,
        VehiclePhotoAngle.Rear => 180,
        VehiclePhotoAngle.RearLeft => 225,
        VehiclePhotoAngle.Left => 270,
        VehiclePhotoAngle.FrontLeft => 315,
        _ => null,
    };

    // ---------- Documento / nota fiscal ----------
    public static DocumentResponse ToResponse(this VehicleDocument d) => new(
        d.Id, d.VehicleId, d.MaintenanceRecordId, d.Title, d.FileName, d.ContentType, d.SizeBytes,
        DownloadUrl: $"/api/documents/{d.Id}/download", d.CreatedAt);

    public static void Apply(this Vehicle v, VehicleRequest r)
    {
        v.Type = r.Type!.Value;
        v.Brand = r.Brand.Trim();
        v.Model = r.Model.Trim();
        v.Year = r.Year!.Value;
        v.Plate = NormalizePlate(r.Plate);
        v.CurrentOdometer = r.CurrentOdometer!.Value;
        v.Color = r.Color?.Trim();
    }

    public static string NormalizePlate(string plate) =>
        plate.Trim().Replace("-", string.Empty).ToUpperInvariant();

    // ---------- Manutenção ----------
    public static MaintenanceResponse ToResponse(this MaintenanceRecord m) => new(
        m.Id, m.VehicleId, m.Category, m.Title, m.Date, m.Odometer, m.LaborCost,
        m.Parts.Select(p => new MaintenancePartResponse(p.Name, p.Quantity, p.UnitPrice, p.Total, p.Brand)).ToList(),
        m.PartsCost, m.TotalCost, m.Workshop, m.Notes);

    public static void Apply(this MaintenanceRecord m, MaintenanceRequest r)
    {
        m.Category = r.Category!.Value;
        m.Title = r.Title.Trim();
        m.Date = DateNormalizer.ToCalendarDate(r.Date!.Value);
        m.Odometer = r.Odometer!.Value;
        m.LaborCost = r.LaborCost ?? 0;
        m.Workshop = r.Workshop?.Trim();
        m.Notes = r.Notes?.Trim();

        m.Parts.Clear();
        foreach (var p in r.Parts ?? [])
        {
            m.Parts.Add(new MaintenancePart
            {
                Name = p.Name.Trim(),
                Quantity = p.Quantity!.Value,
                UnitPrice = p.UnitPrice!.Value,
                Brand = p.Brand?.Trim(),
            });
        }
    }

    // ---------- Combustível ----------
    public static FuelRecordResponse ToResponse(this FuelRecord f) => new(
        f.Id, f.VehicleId, f.Date, f.Odometer, f.Liters, f.PricePerLiter, f.FuelType,
        f.FullTank, f.Station, f.TotalCost);

    public static void Apply(this FuelRecord f, FuelRecordRequest r)
    {
        f.Date = DateNormalizer.ToCalendarDate(r.Date!.Value);
        f.Odometer = r.Odometer!.Value;
        f.Liters = r.Liters!.Value;
        f.PricePerLiter = r.PricePerLiter!.Value;
        f.FuelType = r.FuelType!.Value;
        f.FullTank = r.FullTank ?? true;
        f.Station = r.Station?.Trim();
    }

    // ---------- Lembrete ----------
    public static ReminderResponse ToResponse(this Reminder r, ReminderEvaluation e) => new(
        r.Id, r.VehicleId, r.Type, r.Title, r.DueDate, r.DueOdometer, r.IsDone, r.Notes,
        r.IsRecurring, r.IntervalKm, r.IntervalMonths, r.LastDoneDate, r.LastDoneOdometer,
        e.Status, e.DueBy, e.DaysRemaining, e.KmRemaining, e.EstimatedKmDueDate, e.EffectiveDueDate);

   
    public static void Apply(this Reminder e, ReminderRequest r, int currentOdometer, DateTime today)
    {
        e.Type = r.Type!.Value;
        e.Title = r.Title.Trim();
        e.Notes = r.Notes?.Trim();
        e.IntervalKm = r.IntervalKm;
        e.IntervalMonths = r.IntervalMonths;

        var dueDate = r.DueDate is null ? (DateTime?)null : DateNormalizer.ToCalendarDate(r.DueDate.Value.Date);

        if (e.IsRecurring)
        {
           
            var baseDate = r.LastDoneDate is { } ld ? DateNormalizer.ToCalendarDate(ld.Date) : e.LastDoneDate ?? today.Date;
            var baseOdometer = r.LastDoneOdometer ?? e.LastDoneOdometer ?? currentOdometer;
            e.ScheduleFrom(baseDate, baseOdometer);

          
            if (e.IntervalMonths is null) e.DueDate = dueDate;
            if (e.IntervalKm is null) e.DueOdometer = r.DueOdometer;
        }
        else
        {
            e.DueDate = dueDate;
            e.DueOdometer = r.DueOdometer;
        }

        e.IsDone = r.IsDone ?? false;
        e.ResetNotification();
    }
}


public static class DateNormalizer
{
    public static DateTime ToCalendarDate(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
}
