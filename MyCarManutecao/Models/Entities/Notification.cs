using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Models.Entities;

/// <summary>Notificação exibida na caixa de entrada do app (e enviada por push, se configurado).</summary>
public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid? VehicleId { get; set; }
    public Guid? ReminderId { get; set; }

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime? ReadAt { get; set; }
}

/// <summary>Token FCM de um aparelho do usuário, usado para enviar push.</summary>
public class DeviceToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Token { get; set; } = string.Empty;
    public DevicePlatform Platform { get; set; }
    public DateTime LastSeenAt { get; set; }
}
