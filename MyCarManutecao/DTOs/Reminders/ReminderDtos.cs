using System.ComponentModel.DataAnnotations;
using MyCarManutecao.DTOs.Common;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.Reminders;


public sealed record ReminderRequest(
    [Required] ReminderType? Type,
    [Required, StringLength(120, MinimumLength = 1)] string Title,
    [ReasonableDate] DateTime? DueDate,
    [Range(0, 9_999_999)] int? DueOdometer,
    bool? IsDone,
    [StringLength(2000)] string? Notes,
    [Range(100, 500_000)] int? IntervalKm = null,
    [Range(1, 120)] int? IntervalMonths = null,
    [ReasonableDate] DateTime? LastDoneDate = null,
    [Range(0, 9_999_999)] int? LastDoneOdometer = null) : IValidatableObject
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsRecurring => IntervalKm is > 0 || IntervalMonths is > 0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsRecurring && DueDate is null && DueOdometer is null)
        {
            yield return new ValidationResult(
                "Informe a data e/ou a quilometragem de vencimento, ou um intervalo (interval_km / interval_months).",
                ["due_date", "due_odometer"]);
        }

        if (LastDoneDate is { } last && last.Date > DateTime.Today.AddDays(1))
        {
            yield return new ValidationResult("A última manutenção não pode estar no futuro.", ["last_done_date"]);
        }
    }
}

public sealed record ReminderResponse(
    Guid Id,
    Guid VehicleId,
    ReminderType Type,
    string Title,
    DateTime? DueDate,
    int? DueOdometer,
    bool IsDone,
    string? Notes,
    bool IsRecurring,
    int? IntervalKm,
    int? IntervalMonths,
    DateTime? LastDoneDate,
    int? LastDoneOdometer,
    ReminderStatus Status,
    ReminderDueBy? DueBy,
    int? DaysRemaining,
    int? KmRemaining,
    DateTime? EstimatedKmDueDate,
    DateTime? EffectiveDueDate);

public sealed record VehicleSummary(Guid Id, string Name, string Plate, VehicleType Type);


public sealed record UpcomingReminderResponse(VehicleSummary Vehicle, ReminderResponse Reminder);


public sealed record CompleteReminderRequest(
    [ReasonableDate] DateTime? DoneDate,
    [Range(0, 9_999_999)] int? DoneOdometer);
