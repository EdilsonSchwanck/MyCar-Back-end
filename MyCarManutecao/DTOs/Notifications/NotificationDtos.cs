using System.ComponentModel.DataAnnotations;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.DTOs.Notifications;

public sealed record NotificationResponse(
    Guid Id,
    NotificationType Type,
    string Title,
    string Message,
    Guid? VehicleId,
    Guid? ReminderId,
    bool IsRead,
    DateTime CreatedAt);

/// <summary>Resultado do push de teste: aparelhos encontrados, enviados e tokens inválidos removidos.</summary>
public sealed record TestPushResponse(int Devices, int Sent, int InvalidRemoved);

public sealed record NotificationListResponse(int UnreadCount, IReadOnlyList<NotificationResponse> Items);


public sealed record RegisterDeviceRequest(
    [Required, StringLength(4096, MinimumLength = 20)] string Token,
    [Required] DevicePlatform? Platform);
