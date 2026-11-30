using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MyCarManutecao.Models.Entities;

namespace MyCarManutecao.Services.Notifications;

/// <summary>
/// Sinal para o <see cref="MaintenanceAlertWorker"/> verificar os lembretes agora,
/// sem esperar o próximo ciclo (CheckIntervalMinutes).
/// </summary>
public sealed class MaintenanceAlertTrigger
{
    // Capacidade 1: vários pedidos seguidos viram uma única verificação.
    private readonly Channel<bool> _signal = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Request() => _signal.Writer.TryWrite(true);

    /// <summary>Aguarda um pedido de verificação.</summary>
    public async Task WaitAsync(CancellationToken ct) => await _signal.Reader.ReadAsync(ct);

    /// <summary>Descarta pedidos pendentes (a verificação que vai rodar já cobre todos).</summary>
    public void Drain()
    {
        while (_signal.Reader.TryRead(out _)) { }
    }
}

/// <summary>
/// Pede uma verificação de alertas sempre que um lembrete é criado/alterado ou a
/// quilometragem de um veículo muda, venha a alteração de onde vier (app, manutenção, abastecimento).
/// </summary>
public sealed class MaintenanceAlertChangeInterceptor(MaintenanceAlertTrigger trigger) : SaveChangesInterceptor
{
    // Campos que o próprio job grava: ignorados para não disparar em loop.
    private static readonly HashSet<string> IgnoredReminderProps =
    [
        nameof(Reminder.LastNotifiedStatus),
        nameof(Reminder.LastNotifiedAt),
        nameof(BaseEntity.UpdatedAt),
    ];

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Check(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Check(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void Check(DbContext? context)
    {
        if (context is null) return;

        var relevant =
            context.ChangeTracker.Entries<Reminder>().Any(e =>
                e.State == EntityState.Added ||
                (e.State == EntityState.Modified &&
                 e.Properties.Any(p => p.IsModified && !IgnoredReminderProps.Contains(p.Metadata.Name)))) ||
            context.ChangeTracker.Entries<Vehicle>().Any(e =>
                e.State == EntityState.Modified && e.Property(v => v.CurrentOdometer).IsModified);

        if (relevant) trigger.Request();
    }
}
