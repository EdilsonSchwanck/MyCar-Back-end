using Microsoft.EntityFrameworkCore;
using MyCarManutecao.Data;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Models.Enums;
using MyCarManutecao.Repositories.Interfaces;

namespace MyCarManutecao.Repositories.Implementations;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public Task<User?> GetByGoogleSubjectAsync(string subject, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.GoogleSubject == subject, ct);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public Task<Guid?> GetSecurityStampAsync(Guid id, CancellationToken ct = default) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => (Guid?)u.SecurityStamp)
            .FirstOrDefaultAsync(ct);

    public void Add(User user) => db.Users.Add(user);
    public void Remove(User user) => db.Users.Remove(user);
}

public sealed class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) =>
        db.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByFamilyAsync(Guid familyId, CancellationToken ct = default) =>
        await db.RefreshTokens.Where(t => t.FamilyId == familyId && t.RevokedAt == null).ToListAsync(ct);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserAsync(Guid userId, CancellationToken ct = default) =>
        await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(ct);

    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);
}

public sealed class VehicleRepository(AppDbContext db) : IVehicleRepository
{
    public async Task<IReadOnlyList<Vehicle>> ListByUserAsync(Guid userId, CancellationToken ct = default) =>
        await db.Vehicles.AsNoTracking()
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.CreatedAt)
            .ToListAsync(ct);

    public Task<Vehicle?> GetOwnedAsync(Guid vehicleId, Guid userId, CancellationToken ct = default) =>
        db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && v.UserId == userId, ct);

    public Task<int> CountByUserAsync(Guid userId, CancellationToken ct = default) =>
        db.Vehicles.CountAsync(v => v.UserId == userId, ct);

    public Task<bool> PlateExistsAsync(Guid userId, string plate, Guid? exceptVehicleId, CancellationToken ct = default) =>
        db.Vehicles.AnyAsync(v => v.UserId == userId && v.Plate == plate && v.Id != exceptVehicleId, ct);

    public void Add(Vehicle vehicle) => db.Vehicles.Add(vehicle);
    public void Remove(Vehicle vehicle) => db.Vehicles.Remove(vehicle);
}


public abstract class VehicleScopedRepository<T>(AppDbContext db) : IVehicleScopedRepository<T>
    where T : VehicleOwnedEntity
{
    protected DbSet<T> Set => db.Set<T>();

    protected virtual IQueryable<T> WithIncludes(IQueryable<T> query) => query;
    protected abstract IOrderedQueryable<T> Order(IQueryable<T> query);

    public async Task<IReadOnlyList<T>> ListByVehicleAsync(Guid vehicleId, CancellationToken ct = default) =>
        await Order(WithIncludes(Set.AsNoTracking()).Where(e => e.VehicleId == vehicleId)).ToListAsync(ct);

    public Task<T?> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        WithIncludes(Set)
            .Include(e => e.Vehicle)
            .FirstOrDefaultAsync(e => e.Id == id && e.Vehicle.UserId == userId, ct);

    public void Add(T entity) => Set.Add(entity);
    public void Remove(T entity) => Set.Remove(entity);
}

public sealed class MaintenanceRepository(AppDbContext db)
    : VehicleScopedRepository<MaintenanceRecord>(db), IMaintenanceRepository
{
    protected override IQueryable<MaintenanceRecord> WithIncludes(IQueryable<MaintenanceRecord> query) =>
        query.Include(m => m.Parts);

    protected override IOrderedQueryable<MaintenanceRecord> Order(IQueryable<MaintenanceRecord> query) =>
        query.OrderByDescending(m => m.Date).ThenByDescending(m => m.Odometer);
}

public sealed class FuelRecordRepository(AppDbContext db)
    : VehicleScopedRepository<FuelRecord>(db), IFuelRecordRepository
{
    protected override IOrderedQueryable<FuelRecord> Order(IQueryable<FuelRecord> query) =>
        query.OrderByDescending(f => f.Date).ThenByDescending(f => f.Odometer);
}

public sealed class ReminderRepository(AppDbContext db)
    : VehicleScopedRepository<Reminder>(db), IReminderRepository
{
    protected override IOrderedQueryable<Reminder> Order(IQueryable<Reminder> query) =>
        query.OrderBy(r => r.IsDone).ThenBy(r => r.DueDate).ThenBy(r => r.DueOdometer);

    public async Task<IReadOnlyList<Reminder>> ListOpenByVehicleAndTypeAsync(
        Guid vehicleId, ReminderType type, CancellationToken ct = default) =>
        await Set.Where(r => r.VehicleId == vehicleId && r.Type == type && !r.IsDone).ToListAsync(ct);

    public async Task<IReadOnlyList<Reminder>> ListOpenByUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Include(r => r.Vehicle)
            .Where(r => !r.IsDone && r.Vehicle.UserId == userId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Reminder>> ListOpenBatchAsync(Guid? afterId, int take, CancellationToken ct = default) =>
        await Set.Include(r => r.Vehicle)
            .Where(r => !r.IsDone && (afterId == null || r.Id.CompareTo(afterId.Value) > 0))
            .OrderBy(r => r.Id)
            .Take(take)
            .ToListAsync(ct);
}

public sealed class VehiclePhotoRepository(AppDbContext db)
    : VehicleScopedRepository<VehiclePhoto>(db), IVehiclePhotoRepository
{
    protected override IOrderedQueryable<VehiclePhoto> Order(IQueryable<VehiclePhoto> query) =>
        query.OrderBy(p => p.Sequence).ThenBy(p => p.CreatedAt);

    public Task<int> CountByVehicleAsync(Guid vehicleId, CancellationToken ct = default) =>
        Set.CountAsync(p => p.VehicleId == vehicleId, ct);

    public Task<int?> GetMaxSequenceAsync(Guid vehicleId, CancellationToken ct = default) =>
        Set.Where(p => p.VehicleId == vehicleId).MaxAsync(p => (int?)p.Sequence, ct);

    public Task<Guid?> GetFirstIdAsync(Guid vehicleId, Guid exceptId, CancellationToken ct = default) =>
        Order(Set.AsNoTracking().Where(p => p.VehicleId == vehicleId && p.Id != exceptId))
            .Select(p => (Guid?)p.Id)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<VehiclePhoto>> ListTrackedByVehicleAsync(Guid vehicleId, CancellationToken ct = default) =>
        await Set.Where(p => p.VehicleId == vehicleId).ToListAsync(ct);

    public void RemoveRange(IEnumerable<VehiclePhoto> photos) => Set.RemoveRange(photos);
}

public sealed class VehicleDocumentRepository(AppDbContext db)
    : VehicleScopedRepository<VehicleDocument>(db), IVehicleDocumentRepository
{
    protected override IOrderedQueryable<VehicleDocument> Order(IQueryable<VehicleDocument> query) =>
        query.OrderByDescending(d => d.CreatedAt);

    public async Task<IReadOnlyList<VehicleDocument>> ListByVehicleAsync(
        Guid vehicleId, Guid? maintenanceId, CancellationToken ct = default) =>
        await Order(Set.AsNoTracking()
                .Where(d => d.VehicleId == vehicleId && (maintenanceId == null || d.MaintenanceRecordId == maintenanceId)))
            .ToListAsync(ct);

    public Task<int> CountByVehicleAsync(Guid vehicleId, CancellationToken ct = default) =>
        Set.CountAsync(d => d.VehicleId == vehicleId, ct);
}

public sealed class OdometerHistoryRepository(AppDbContext db) : IOdometerHistoryRepository
{
    public async Task<IReadOnlyList<OdometerPoint>> ListSinceAsync(
        IReadOnlyCollection<Guid> vehicleIds, DateTime since, CancellationToken ct = default)
    {
        if (vehicleIds.Count == 0) return [];

        // UNION ALL no banco: projeção anônima (traduzível); o record é montado depois.
        var fuel = db.FuelRecords.AsNoTracking()
            .Where(f => vehicleIds.Contains(f.VehicleId) && f.Date >= since)
            .Select(f => new { f.VehicleId, f.Date, f.Odometer });

        var maintenance = db.Maintenances.AsNoTracking()
            .Where(m => vehicleIds.Contains(m.VehicleId) && m.Date >= since)
            .Select(m => new { m.VehicleId, m.Date, m.Odometer });

        var rows = await fuel.Concat(maintenance).ToListAsync(ct);
        return rows.Select(r => new OdometerPoint(r.VehicleId, r.Date, r.Odometer)).ToList();
    }
}

public sealed class NotificationRepository(AppDbContext db) : INotificationRepository
{
    public async Task<IReadOnlyList<Notification>> ListByUserAsync(Guid userId, bool unreadOnly, int take, CancellationToken ct = default) =>
        await db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId && (!unreadOnly || n.ReadAt == null))
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .ToListAsync(ct);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct = default) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);

    public Task<Notification?> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);

    public Task<int> MarkAllReadAsync(Guid userId, DateTime readAt, CancellationToken ct = default) =>
        db.Notifications
            .Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, readAt), ct);

    public Task<int> DeleteOlderThanAsync(DateTime limit, CancellationToken ct = default) =>
        db.Notifications.Where(n => n.CreatedAt < limit).ExecuteDeleteAsync(ct);

    public void Add(Notification notification) => db.Notifications.Add(notification);
    public void Remove(Notification notification) => db.Notifications.Remove(notification);
}

public sealed class DeviceTokenRepository(AppDbContext db) : IDeviceTokenRepository
{
    public Task<DeviceToken?> GetByTokenAsync(string token, CancellationToken ct = default) =>
        db.DeviceTokens.FirstOrDefaultAsync(d => d.Token == token, ct);

    public async Task<IReadOnlyList<DeviceToken>> ListByUserAsync(Guid userId, CancellationToken ct = default) =>
        await db.DeviceTokens.AsNoTracking().Where(d => d.UserId == userId).ToListAsync(ct);

    public Task<int> DeleteTokensAsync(IReadOnlyCollection<string> tokens, CancellationToken ct = default) =>
        db.DeviceTokens.Where(d => tokens.Contains(d.Token)).ExecuteDeleteAsync(ct);

    public void Add(DeviceToken token) => db.DeviceTokens.Add(token);
    public void Remove(DeviceToken token) => db.DeviceTokens.Remove(token);
}
