using MyCarManutecao.DTOs.Notifications;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;

namespace MyCarManutecao.Services.Notifications;

public interface INotificationService
{
    Task<NotificationListResponse> ListAsync(bool unreadOnly, int take, CancellationToken ct = default);
    Task MarkAsReadAsync(Guid id, CancellationToken ct = default);
    Task MarkAllAsReadAsync(CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task RegisterDeviceAsync(RegisterDeviceRequest request, CancellationToken ct = default);
    Task UnregisterDeviceAsync(string token, CancellationToken ct = default);
    Task<TestPushResponse> SendTestPushAsync(CancellationToken ct = default);
}

public sealed class NotificationService(
    INotificationRepository notifications,
    IDeviceTokenRepository devices,
    IUnitOfWork uow,
    ICurrentUser currentUser,
    IPushNotificationSender push,
    TimeProvider clock) : INotificationService
{
    private const int MaxDevicesPerUser = 10;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<NotificationListResponse> ListAsync(bool unreadOnly, int take, CancellationToken ct = default)
    {
        var userId = currentUser.UserId;
        var items = await notifications.ListByUserAsync(userId, unreadOnly, Math.Clamp(take, 1, 100), ct);
        var unread = await notifications.CountUnreadAsync(userId, ct);
        return new NotificationListResponse(unread, items
            .Select(n => new NotificationResponse(n.Id, n.Type, n.Title, n.Message, n.VehicleId, n.ReminderId, n.ReadAt is not null, n.CreatedAt))
            .ToList());
    }

    public async Task MarkAsReadAsync(Guid id, CancellationToken ct = default)
    {
        var n = await GetOwnedOrThrowAsync(id, ct);
        n.ReadAt ??= Now;
        await uow.SaveChangesAsync(ct);
    }

    public Task MarkAllAsReadAsync(CancellationToken ct = default) =>
        notifications.MarkAllReadAsync(currentUser.UserId, Now, ct);

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        notifications.Remove(await GetOwnedOrThrowAsync(id, ct));
        await uow.SaveChangesAsync(ct);
    }

    public async Task RegisterDeviceAsync(RegisterDeviceRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UserId;
        var token = request.Token.Trim();
        var existing = await devices.GetByTokenAsync(token, ct);

        if (existing is not null)
        {
           
            existing.UserId = userId;
            existing.Platform = request.Platform!.Value;
            existing.LastSeenAt = Now;
        }
        else
        {
            var mine = await devices.ListByUserAsync(userId, ct);
            if (mine.Count >= MaxDevicesPerUser)
            {
                // Remove o aparelho mais antigo para não acumular tokens.
                await devices.DeleteTokensAsync([mine.MinBy(d => d.LastSeenAt)!.Token], ct);
            }

            devices.Add(new DeviceToken { UserId = userId, Token = token, Platform = request.Platform!.Value, LastSeenAt = Now });
        }

        await uow.SaveChangesAsync(ct);
    }

    public async Task UnregisterDeviceAsync(string token, CancellationToken ct = default)
    {
        var existing = await devices.GetByTokenAsync(token, ct);
        if (existing is not null && existing.UserId == currentUser.UserId)
        {
            devices.Remove(existing);
            await uow.SaveChangesAsync(ct);
        }
    }

    /// <summary>Envia um push de teste para todos os aparelhos registrados do usuário logado.</summary>
    public async Task<TestPushResponse> SendTestPushAsync(CancellationToken ct = default)
    {
        if (push is NoOpPushNotificationSender)
        {
            throw new BusinessRuleException("Push desabilitado: configure Firebase:CredentialsPath e reinicie a API.");
        }

        var tokens = (await devices.ListByUserAsync(currentUser.UserId, ct)).Select(d => d.Token).ToList();
        if (tokens.Count == 0)
        {
            throw new BusinessRuleException("Nenhum aparelho registrado. Chame POST /api/notifications/devices pelo app primeiro.");
        }

        IReadOnlyList<string> invalid;
        try
        {
            invalid = await push.SendAsync(tokens, new PushMessage(
                "Teste do MyCar 🚗",
                $"Se você está vendo isto, o push funciona! ({Now:HH:mm:ss} UTC)",
                new Dictionary<string, string> { ["type"] = "Test" }), ct);
        }
        catch (FirebaseAdmin.FirebaseException ex)
        {
            throw new BusinessRuleException($"O Firebase recusou o envio: {ex.Message}");
        }

        if (invalid.Count > 0)
        {
            await devices.DeleteTokensAsync(invalid, ct);
        }

        return new TestPushResponse(tokens.Count, tokens.Count - invalid.Count, invalid.Count);
    }

    private async Task<Notification> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await notifications.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Notificação não encontrada.");
}
