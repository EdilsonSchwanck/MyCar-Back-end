using MyCarManutecao.DTOs.Vehicles;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Mappings;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;
using MyCarManutecao.Services.Storage;

namespace MyCarManutecao.Services.Implementations;

public sealed class VehicleService(
    IVehicleRepository vehicles,
    IUnitOfWork uow,
    ICurrentUser currentUser,
    IFileStorage storage,
    ILogger<VehicleService> logger) : IVehicleService
{
    private const int MaxVehiclesPerUser = 50;

    public async Task<IReadOnlyList<VehicleResponse>> ListAsync(CancellationToken ct = default) =>
        (await vehicles.ListByUserAsync(currentUser.UserId, ct)).Select(v => v.ToResponse()).ToList();

    public async Task<VehicleResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        (await GetOwnedOrThrowAsync(id, ct)).ToResponse();

    public async Task<VehicleResponse> CreateAsync(VehicleRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UserId;
        if (await vehicles.CountByUserAsync(userId, ct) >= MaxVehiclesPerUser)
        {
            throw new BusinessRuleException($"Limite de {MaxVehiclesPerUser} veículos por conta atingido.");
        }

        await EnsurePlateIsFreeAsync(userId, request.Plate, exceptId: null, ct);

        var vehicle = new Vehicle { UserId = userId };
        vehicle.Apply(request);
        vehicles.Add(vehicle);
        await uow.SaveChangesAsync(ct);
        return vehicle.ToResponse();
    }

    public async Task<VehicleResponse> UpdateAsync(Guid id, VehicleRequest request, CancellationToken ct = default)
    {
        var vehicle = await GetOwnedOrThrowAsync(id, ct);
        await EnsurePlateIsFreeAsync(vehicle.UserId, request.Plate, exceptId: id, ct);

        if (request.CurrentOdometer < vehicle.CurrentOdometer)
        {
            throw new BusinessRuleException("A quilometragem atual não pode ser menor que a já registrada.");
        }

        vehicle.Apply(request);
        await uow.SaveChangesAsync(ct);
        return vehicle.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var vehicle = await GetOwnedOrThrowAsync(id, ct);
        vehicles.Remove(vehicle);
        await uow.SaveChangesAsync(ct);

      
        await StorageCleanup.TryDeletePrefixAsync(storage, StorageKeys.VehiclePrefix(vehicle.UserId, vehicle.Id), logger);
    }

    private async Task<Vehicle> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await vehicles.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Veículo não encontrado.");

    private async Task EnsurePlateIsFreeAsync(Guid userId, string plate, Guid? exceptId, CancellationToken ct)
    {
        if (await vehicles.PlateExistsAsync(userId, EntityMappings.NormalizePlate(plate), exceptId, ct))
        {
            throw new ConflictException("Você já possui um veículo com esta placa.");
        }
    }
}
