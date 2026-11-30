using MyCarManutecao.DTOs.Fuel;
using MyCarManutecao.DTOs.Maintenances;

using MyCarManutecao.Exceptions;
using MyCarManutecao.Mappings;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;

namespace MyCarManutecao.Services.Implementations;


public interface IVehicleOwnershipGuard
{
    Task<Vehicle> GetOwnedVehicleAsync(Guid vehicleId, CancellationToken ct = default);
}

public sealed class VehicleOwnershipGuard(IVehicleRepository vehicles, ICurrentUser currentUser) : IVehicleOwnershipGuard
{
    public async Task<Vehicle> GetOwnedVehicleAsync(Guid vehicleId, CancellationToken ct = default) =>
        await vehicles.GetOwnedAsync(vehicleId, currentUser.UserId, ct)
        ?? throw new NotFoundException("Veículo não encontrado.");
}

public sealed class MaintenanceService(
    IMaintenanceRepository repository,
    IVehicleOwnershipGuard guard,
    IRecurringReminderSync reminderSync,
    IUnitOfWork uow,
    ICurrentUser currentUser) : IMaintenanceService
{
    public async Task<IReadOnlyList<MaintenanceResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        return (await repository.ListByVehicleAsync(vehicleId, ct)).Select(m => m.ToResponse()).ToList();
    }

    public async Task<MaintenanceResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        (await GetOwnedOrThrowAsync(id, ct)).ToResponse();

    public async Task<MaintenanceResponse> CreateAsync(Guid vehicleId, MaintenanceRequest request, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var record = new MaintenanceRecord { VehicleId = vehicle.Id };
        record.Apply(request);
        vehicle.RegisterOdometer(record.Odometer);

        repository.Add(record);
        await reminderSync.OnMaintenanceRegisteredAsync(record, ct);
        await uow.SaveChangesAsync(ct);
        return record.ToResponse();
    }

    public async Task<MaintenanceResponse> UpdateAsync(Guid id, MaintenanceRequest request, CancellationToken ct = default)
    {
        var record = await GetOwnedOrThrowAsync(id, ct);
        record.Apply(request);
        record.Vehicle.RegisterOdometer(record.Odometer);
        await reminderSync.OnMaintenanceRegisteredAsync(record, ct);
        await uow.SaveChangesAsync(ct);
        return record.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        repository.Remove(await GetOwnedOrThrowAsync(id, ct));
        await uow.SaveChangesAsync(ct);
    }

    private async Task<MaintenanceRecord> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await repository.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Manutenção não encontrada.");
}

public sealed class FuelRecordService(
    IFuelRecordRepository repository,
    IVehicleOwnershipGuard guard,
    IUnitOfWork uow,
    ICurrentUser currentUser) : IFuelRecordService
{
    public async Task<IReadOnlyList<FuelRecordResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        return (await repository.ListByVehicleAsync(vehicleId, ct)).Select(f => f.ToResponse()).ToList();
    }

    public async Task<FuelRecordResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        (await GetOwnedOrThrowAsync(id, ct)).ToResponse();

    public async Task<FuelRecordResponse> CreateAsync(Guid vehicleId, FuelRecordRequest request, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var record = new FuelRecord { VehicleId = vehicle.Id };
        record.Apply(request);
        vehicle.RegisterOdometer(record.Odometer);

        repository.Add(record);
        await uow.SaveChangesAsync(ct);
        return record.ToResponse();
    }

    public async Task<FuelRecordResponse> UpdateAsync(Guid id, FuelRecordRequest request, CancellationToken ct = default)
    {
        var record = await GetOwnedOrThrowAsync(id, ct);
        record.Apply(request);
        record.Vehicle.RegisterOdometer(record.Odometer);
        await uow.SaveChangesAsync(ct);
        return record.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        repository.Remove(await GetOwnedOrThrowAsync(id, ct));
        await uow.SaveChangesAsync(ct);
    }

    private async Task<FuelRecord> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await repository.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Abastecimento não encontrado.");
}
