using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Services.Implementations;

public sealed record ReminderEvaluation(
    ReminderStatus Status,
    ReminderDueBy? DueBy,
    int? DaysRemaining,
    int? KmRemaining,
    DateTime? EstimatedKmDueDate,
    DateTime? EffectiveDueDate);


public sealed class ReminderEvaluator
{
    
    public const int SoonDays = 30;
    public const int SoonKm = 1000;

    public ReminderEvaluation Evaluate(Reminder reminder, int currentOdometer, double? avgKmPerDay, DateTime today)
    {
        today = today.Date;

        int? days = reminder.DueDate is { } due ? (int)(due.Date - today).TotalDays : null;
        int? km = reminder.DueOdometer is { } dueKm ? dueKm - currentOdometer : null;

        DateTime? kmDate = null;
        if (km is { } k)
        {
            if (k <= 0) kmDate = today;
            else if (avgKmPerDay is > 0) kmDate = today.AddDays(Math.Ceiling(k / avgKmPerDay.Value));
        }

       
        ReminderDueBy? dueBy = null;
        DateTime? effective = null;
        if (reminder.DueDate?.Date is { } dueDate && kmDate is { } kmDue)
        {
            (dueBy, effective) = kmDue < dueDate ? (ReminderDueBy.Km, kmDue) : (ReminderDueBy.Date, dueDate);
        }
        else if (reminder.DueDate?.Date is { } onlyDate)
        {
            
            (dueBy, effective) = (ReminderDueBy.Date, onlyDate);
        }
        else if (km is not null)
        {
            (dueBy, effective) = (ReminderDueBy.Km, kmDate);
        }

        if (reminder.IsDone)
        {
            return new ReminderEvaluation(ReminderStatus.Done, dueBy, days, km, kmDate, effective);
        }

        var status =
            (days is < 0 || km is <= 0) ? ReminderStatus.Overdue :
            (days is <= SoonDays || km is <= SoonKm || (kmDate is { } e && (e - today).TotalDays <= SoonDays))
                ? ReminderStatus.DueSoon
                : ReminderStatus.Upcoming;

        return new ReminderEvaluation(status, dueBy, days, km, kmDate, effective);
    }
}
