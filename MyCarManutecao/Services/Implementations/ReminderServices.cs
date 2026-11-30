using MyCarManutecao.DTOs.Reminders;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Mappings;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Services.Implementations;


public interface IVehicleUsageEstimator
{
    Task<IReadOnlyDictionary<Guid, double>> GetAverageKmPerDayAsync(
        IReadOnlyCollection<Guid> vehicleIds, DateTime today, CancellationToken ct = default);
}

public sealed class VehicleUsageEstimator(IOdometerHistoryRepository history) : IVehicleUsageEstimator
{

    private const int RecentWindowDays = 365;
    private const int MinSpanDays = 7;

    public async Task<IReadOnlyDictionary<Guid, double>> GetAverageKmPerDayAsync(
        IReadOnlyCollection<Guid> vehicleIds, DateTime today, CancellationToken ct = default)
    {
        var result = Compute(await history.ListSinceAsync(vehicleIds, today.AddDays(-RecentWindowDays), ct));

        var missing = vehicleIds.Where(id => !result.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            foreach (var (id, avg) in Compute(await history.ListSinceAsync(missing, DateTime.MinValue, ct)))
            {
                result[id] = avg;
            }
        }

        return result;
    }

    private static Dictionary<Guid, double> Compute(IReadOnlyList<OdometerPoint> points) =>
        points.GroupBy(p => p.VehicleId)
            .Select(g =>
            {
                var first = g.MinBy(p => p.Date)!;
                var last = g.MaxBy(p => p.Date)!;
                var days = (last.Date - first.Date).TotalDays;
                var km = g.Max(p => p.Odometer) - g.Min(p => p.Odometer);
                return (g.Key, Avg: days >= MinSpanDays && km > 0 ? km / days : (double?)null);
            })
            .Where(x => x.Avg is not null)
            .ToDictionary(x => x.Key, x => x.Avg!.Value);
}


public interface IRecurringReminderSync
{
    Task OnMaintenanceRegisteredAsync(MaintenanceRecord record, CancellationToken ct = default);
}

public sealed class RecurringReminderSync(IReminderRepository reminders) : IRecurringReminderSync
{
    public async Task OnMaintenanceRegisteredAsync(MaintenanceRecord record, CancellationToken ct = default)
    {
        if (MapCategory(record.Category) is not { } type) return;

        foreach (var reminder in await reminders.ListOpenByVehicleAndTypeAsync(record.VehicleId, type, ct))
        {
            // Ignora lançamentos retroativos, anteriores ao ciclo atual.
            var cycleStart = reminder.LastDoneDate ?? reminder.CreatedAt.Date;
            var isNewer = record.Date.Date > cycleStart.Date ||
                          (record.Date.Date == cycleStart.Date && record.Odometer > (reminder.LastDoneOdometer ?? -1));
            if (isNewer)
            {
                reminder.Complete(record.Date.Date, record.Odometer);
            }
        }
    }

    private static ReminderType? MapCategory(MaintenanceCategory category) => category switch
    {
        MaintenanceCategory.Revision => ReminderType.Revision,
        MaintenanceCategory.OilChange => ReminderType.OilChange,
        MaintenanceCategory.Tires => ReminderType.Tires,
        MaintenanceCategory.Brakes => ReminderType.Brakes,
        _ => null,
    };
}

public sealed class ReminderService(
    IReminderRepository repository,
    IVehicleOwnershipGuard guard,
    IVehicleUsageEstimator usage,
    ReminderEvaluator evaluator,
    IUnitOfWork uow,
    ICurrentUser currentUser,
    TimeProvider clock) : IReminderService
{
    private DateTime Today => clock.GetLocalNow().Date;

    public async Task<IReadOnlyList<ReminderResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var list = await repository.ListByVehicleAsync(vehicleId, ct);
        var avg = await AvgKmPerDayAsync(vehicle.Id, ct);

        return list
            .Select(r => r.ToResponse(evaluator.Evaluate(r, vehicle.CurrentOdometer, avg, Today)))
            .OrderBy(r => r.Status)                       // vencidos → em breve → próximos → concluídos
            .ThenBy(r => r.EffectiveDueDate ?? DateTime.MaxValue)
            .ToList();
    }

    public async Task<IReadOnlyList<UpcomingReminderResponse>> ListUpcomingAsync(bool onlyAlerts, CancellationToken ct = default)
    {
        var open = await repository.ListOpenByUserAsync(currentUser.UserId, ct);
        var avgs = await usage.GetAverageKmPerDayAsync(open.Select(r => r.VehicleId).Distinct().ToList(), Today, ct);

        return open
            .Select(r => new UpcomingReminderResponse(
                new VehicleSummary(r.Vehicle.Id, $"{r.Vehicle.Brand} {r.Vehicle.Model}", r.Vehicle.Plate, r.Vehicle.Type),
                r.ToResponse(evaluator.Evaluate(r, r.Vehicle.CurrentOdometer, avgs.GetValueOrDefault(r.VehicleId), Today))))
            .Where(x => !onlyAlerts || x.Reminder.Status is ReminderStatus.Overdue or ReminderStatus.DueSoon)
            .OrderBy(x => x.Reminder.Status)
            .ThenBy(x => x.Reminder.EffectiveDueDate ?? DateTime.MaxValue)
            .ToList();
    }

    public async Task<ReminderResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        await ToResponseAsync(await GetOwnedOrThrowAsync(id, ct), ct);

    public async Task<ReminderResponse> CreateAsync(Guid vehicleId, ReminderRequest request, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var reminder = new Reminder { VehicleId = vehicle.Id, Vehicle = vehicle };
        reminder.Apply(request, vehicle.CurrentOdometer, Today);

        repository.Add(reminder);
        await uow.SaveChangesAsync(ct);
        return await ToResponseAsync(reminder, ct);
    }

    public async Task<ReminderResponse> UpdateAsync(Guid id, ReminderRequest request, CancellationToken ct = default)
    {
        var reminder = await GetOwnedOrThrowAsync(id, ct);
        reminder.Apply(request, reminder.Vehicle.CurrentOdometer, Today);
        await uow.SaveChangesAsync(ct);
        return await ToResponseAsync(reminder, ct);
    }

    public async Task<ReminderResponse> CompleteAsync(Guid id, CompleteReminderRequest request, CancellationToken ct = default)
    {
        var reminder = await GetOwnedOrThrowAsync(id, ct);
        var vehicle = reminder.Vehicle;

        var doneDate = request.DoneDate is { } d ? DateNormalizer.ToCalendarDate(d.Date) : Today;
        var doneOdometer = request.DoneOdometer ?? vehicle.CurrentOdometer;
        if (doneDate > Today) throw new BusinessRuleException("A data da manutenção não pode estar no futuro.");

        vehicle.RegisterOdometer(doneOdometer);
        reminder.Complete(doneDate, doneOdometer);
        await uow.SaveChangesAsync(ct);
        return await ToResponseAsync(reminder, ct);
    }

    public async Task<ReminderResponse> SetDoneAsync(Guid id, bool isDone, CancellationToken ct = default)
    {
        if (isDone) return await CompleteAsync(id, new CompleteReminderRequest(null, null), ct);

        var reminder = await GetOwnedOrThrowAsync(id, ct);
        reminder.Reopen();
        await uow.SaveChangesAsync(ct);
        return await ToResponseAsync(reminder, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        repository.Remove(await GetOwnedOrThrowAsync(id, ct));
        await uow.SaveChangesAsync(ct);
    }

    private async Task<ReminderResponse> ToResponseAsync(Reminder reminder, CancellationToken ct)
    {
        var avg = await AvgKmPerDayAsync(reminder.VehicleId, ct);
        return reminder.ToResponse(evaluator.Evaluate(reminder, reminder.Vehicle.CurrentOdometer, avg, Today));
    }

    private async Task<double?> AvgKmPerDayAsync(Guid vehicleId, CancellationToken ct) =>
        (await usage.GetAverageKmPerDayAsync([vehicleId], Today, ct)).TryGetValue(vehicleId, out var v) ? v : null;

    private async Task<Reminder> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await repository.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Lembrete não encontrado.");
}
