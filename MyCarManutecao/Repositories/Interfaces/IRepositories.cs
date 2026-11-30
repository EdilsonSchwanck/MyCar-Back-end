using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Repositories.Interfaces;

/// <summary>Confirma as alterações de todos os repositórios em uma única transação.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<User?> GetByGoogleSubjectAsync(string subject, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default);
    Task<Guid?> GetSecurityStampAsync(Guid id, CancellationToken ct = default);
    void Add(User user);
    void Remove(User user);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByFamilyAsync(Guid familyId, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByUserAsync(Guid userId, CancellationToken ct = default);
    void Add(RefreshToken token);
}

public interface IVehicleRepository
{
    Task<IReadOnlyList<Vehicle>> ListByUserAsync(Guid userId, CancellationToken ct = default);

   
    Task<Vehicle?> GetOwnedAsync(Guid vehicleId, Guid userId, CancellationToken ct = default);

    Task<int> CountByUserAsync(Guid userId, CancellationToken ct = default);
    Task<bool> PlateExistsAsync(Guid userId, string plate, Guid? exceptVehicleId, CancellationToken ct = default);
    void Add(Vehicle vehicle);
    void Remove(Vehicle vehicle);
}


public interface IVehicleScopedRepository<T> where T : VehicleOwnedEntity
{
    Task<IReadOnlyList<T>> ListByVehicleAsync(Guid vehicleId, CancellationToken ct = default);

  
    Task<T?> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct = default);

    void Add(T entity);
    void Remove(T entity);
}

public interface IMaintenanceRepository : IVehicleScopedRepository<MaintenanceRecord>;

public interface IFuelRecordRepository : IVehicleScopedRepository<FuelRecord>;

public interface IReminderRepository : IVehicleScopedRepository<Reminder>
{
    /// <summary>Lembretes em aberto de um tipo (para fechar o ciclo quando a manutenção é registrada).</summary>
    Task<IReadOnlyList<Reminder>> ListOpenByVehicleAndTypeAsync(Guid vehicleId, ReminderType type, CancellationToken ct = default);

    /// <summary>Lembretes em aberto de todos os veículos do usuário (com o veículo carregado).</summary>
    Task<IReadOnlyList<Reminder>> ListOpenByUserAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Lote de lembretes em aberto de todos os usuários, paginado por Id (job de alertas).</summary>
    Task<IReadOnlyList<Reminder>> ListOpenBatchAsync(Guid? afterId, int take, CancellationToken ct = default);
}

public interface IVehiclePhotoRepository : IVehicleScopedRepository<VehiclePhoto>
{
    Task<int> CountByVehicleAsync(Guid vehicleId, CancellationToken ct = default);
    Task<int?> GetMaxSequenceAsync(Guid vehicleId, CancellationToken ct = default);

    /// <summary>Primeira foto (pela ordem de captura) diferente de <paramref name="exceptId"/> — nova capa.</summary>
    Task<Guid?> GetFirstIdAsync(Guid vehicleId, Guid exceptId, CancellationToken ct = default);

    Task<IReadOnlyList<VehiclePhoto>> ListTrackedByVehicleAsync(Guid vehicleId, CancellationToken ct = default);
    void RemoveRange(IEnumerable<VehiclePhoto> photos);
}

public interface IVehicleDocumentRepository : IVehicleScopedRepository<VehicleDocument>
{
    Task<IReadOnlyList<VehicleDocument>> ListByVehicleAsync(Guid vehicleId, Guid? maintenanceId, CancellationToken ct = default);
    Task<int> CountByVehicleAsync(Guid vehicleId, CancellationToken ct = default);
}


public sealed record OdometerPoint(Guid VehicleId, DateTime Date, int Odometer);

public interface IOdometerHistoryRepository
{
    Task<IReadOnlyList<OdometerPoint>> ListSinceAsync(IReadOnlyCollection<Guid> vehicleIds, DateTime since, CancellationToken ct = default);
}

public interface INotificationRepository
{
    Task<IReadOnlyList<Notification>> ListByUserAsync(Guid userId, bool unreadOnly, int take, CancellationToken ct = default);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default);
    Task<Notification?> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<int> MarkAllReadAsync(Guid userId, DateTime readAt, CancellationToken ct = default);
    Task<int> DeleteOlderThanAsync(DateTime limit, CancellationToken ct = default);
    void Add(Notification notification);
    void Remove(Notification notification);
}

public interface IDeviceTokenRepository
{
    Task<DeviceToken?> GetByTokenAsync(string token, CancellationToken ct = default);
    Task<IReadOnlyList<DeviceToken>> ListByUserAsync(Guid userId, CancellationToken ct = default);
    Task<int> DeleteTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken ct = default);
    void Add(DeviceToken token);
    void Remove(DeviceToken token);
}
