using System.Globalization;
using Microsoft.Extensions.Options;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;
using MyCarManutecao.Options;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Services.Implementations;

namespace MyCarManutecao.Services.Notifications;

/// <summary>Monta o texto do aviso (SRP: só formatação, sem I/O).</summary>
public sealed class MaintenanceAlertMessageBuilder
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public (NotificationType Type, string Title, string Message) Build(Reminder reminder, ReminderEvaluation e)
    {
        var vehicle = $"{reminder.Vehicle.Brand} {reminder.Vehicle.Model} ({reminder.Vehicle.Plate})";
        var subject = $"{reminder.Title} do {vehicle}";

        if (e.Status == ReminderStatus.Overdue)
        {
            var detail = e.DueBy == ReminderDueBy.Km && e.KmRemaining is { } km
                ? $"passou {Km(-km)} da quilometragem prevista ({Km(reminder.DueOdometer!.Value)})"
                : e.DaysRemaining is { } d
                    ? $"venceu {(d == 0 ? "hoje" : $"há {-d} dia(s)")} ({Date(reminder.DueDate!.Value)})"
                    : "está vencida";
            return (NotificationType.MaintenanceOverdue, "Manutenção atrasada", $"{subject}: {detail}.");
        }

        var soon = e.DueBy switch
        {
            ReminderDueBy.Km when e.KmRemaining is { } km && e.EstimatedKmDueDate is { } est =>
                $"faltam {Km(km)} (previsão: {Date(est)})",
            ReminderDueBy.Km when e.KmRemaining is { } km =>
                $"faltam {Km(km)}",
            _ when e.DaysRemaining is { } d =>
                $"vence {(d == 0 ? "hoje" : $"em {d} dia(s)")} ({Date(reminder.DueDate!.Value)})",
            _ => "está próxima",
        };
        return (NotificationType.MaintenanceDueSoon, "Manutenção se aproximando", $"{subject}: {soon}.");
    }

    private static string Km(int km) => $"{km.ToString("N0", PtBr)} km";
    private static string Date(DateTime d) => d.ToString("dd/MM/yyyy", PtBr);
}

public interface IMaintenanceAlertService
{
    /// <summary>Verifica todos os lembretes em aberto e gera avisos novos. Retorna quantos foram gerados.</summary>
    Task<int> RunAsync(CancellationToken ct = default);
}


public sealed class MaintenanceAlertService(
    IReminderRepository reminders,
    INotificationRepository notifications,
    IDeviceTokenRepository devices,
    IVehicleUsageEstimator usage,
    ReminderEvaluator evaluator,
    MaintenanceAlertMessageBuilder messages,
    IPushNotificationSender push,
    IUnitOfWork uow,
    IOptions<NotificationOptions> options,
    TimeProvider clock,
    ILogger<MaintenanceAlertService> logger) : IMaintenanceAlertService
{
    private const int BatchSize = 200;

    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var today = clock.GetLocalNow().Date;
        var now = clock.GetUtcNow().UtcDateTime;
        var created = 0;
        Guid? cursor = null;

        while (true)
        {
            var batch = await reminders.ListOpenBatchAsync(cursor, BatchSize, ct);
            if (batch.Count == 0) break;
            cursor = batch[^1].Id;

            var avgs = await usage.GetAverageKmPerDayAsync(batch.Select(r => r.VehicleId).Distinct().ToList(), today, ct);
            var pushes = new List<(Guid UserId, Notification Notification)>();

            foreach (var reminder in batch)
            {
                var eval = evaluator.Evaluate(reminder, reminder.Vehicle.CurrentOdometer, avgs.GetValueOrDefault(reminder.VehicleId), today);
                if (eval.Status is not (ReminderStatus.DueSoon or ReminderStatus.Overdue)) continue;
                if (reminder.LastNotifiedStatus == eval.Status) continue;

                var (type, title, message) = messages.Build(reminder, eval);
                var notification = new Notification
                {
                    UserId = reminder.Vehicle.UserId,
                    VehicleId = reminder.VehicleId,
                    ReminderId = reminder.Id,
                    Type = type,
                    Title = title,
                    Message = message,
                };
                notifications.Add(notification);
                reminder.LastNotifiedStatus = eval.Status;
                reminder.LastNotifiedAt = now;
                pushes.Add((notification.UserId, notification));
            }

            await uow.SaveChangesAsync(ct);
            created += pushes.Count;
            await SendPushesAsync(pushes, ct);

            if (batch.Count < BatchSize) break;
        }

        var removed = await notifications.DeleteOlderThanAsync(now.AddDays(-options.Value.RetentionDays), ct);
        logger.LogInformation("Verificação de lembretes concluída: {Created} aviso(s) gerado(s), {Removed} antigo(s) removido(s).",
            created, removed);
        return created;
    }

    private async Task SendPushesAsync(List<(Guid UserId, Notification Notification)> pushes, CancellationToken ct)
    {
        foreach (var group in pushes.GroupBy(p => p.UserId))
        {
            try
            {
                var tokens = (await devices.ListByUserAsync(group.Key, ct)).Select(d => d.Token).ToList();
                if (tokens.Count == 0) continue;

                foreach (var (_, n) in group)
                {
                    var invalid = await push.SendAsync(tokens, new PushMessage(n.Title, n.Message, new Dictionary<string, string>
                    {
                        ["notification_id"] = n.Id.ToString(),
                        ["reminder_id"] = n.ReminderId?.ToString() ?? string.Empty,
                        ["vehicle_id"] = n.VehicleId?.ToString() ?? string.Empty,
                        ["type"] = n.Type.ToString(),
                    }), ct);

                    if (invalid.Count > 0)
                    {
                        await devices.DeleteTokensAsync(invalid, ct);
                        tokens.RemoveAll(invalid.Contains);
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                
                logger.LogWarning(ex, "Falha ao enviar push para o usuário {UserId}", group.Key);
            }
        }
    }
}


public sealed class MaintenanceAlertWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<NotificationOptions> options,
    MaintenanceAlertTrigger trigger,
    ILogger<MaintenanceAlertWorker> logger) : BackgroundService
{
    /// <summary>Espera depois de uma alteração: agrupa salvamentos seguidos numa única verificação.</summary>
    private static readonly TimeSpan Debounce = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Job de alertas de manutenção desabilitado.");
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        var interval = TimeSpan.FromMinutes(options.Value.CheckIntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            trigger.Drain(); // esta verificação já cobre os pedidos feitos até aqui
            await RunOnceAsync(stoppingToken);

            // Próxima verificação: no fim do intervalo OU logo após um lembrete/quilometragem mudar.
            using var wait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            wait.CancelAfter(interval);
            try
            {
                await trigger.WaitAsync(wait.Token);
                await Task.Delay(Debounce, stoppingToken);
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                // Intervalo terminou sem alterações: verificação periódica normal.
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IMaintenanceAlertService>().RunAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Erro ao verificar lembretes de manutenção.");
        }
    }
}
