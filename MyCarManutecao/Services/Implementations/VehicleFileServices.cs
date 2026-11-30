using MyCarManutecao.DTOs.Documents;
using MyCarManutecao.DTOs.Vehicles;
using MyCarManutecao.Exceptions;
using MyCarManutecao.Mappings;
using MyCarManutecao.Models.Entities;
using MyCarManutecao.Repositories.Interfaces;
using MyCarManutecao.Security;
using MyCarManutecao.Services.Interfaces;
using MyCarManutecao.Services.Storage;

namespace MyCarManutecao.Services.Implementations;


public sealed class VehiclePhotoService(
    IVehiclePhotoRepository repository,
    IVehicleOwnershipGuard guard,
    IFileStorage storage,
    IUnitOfWork uow,
    ICurrentUser currentUser,
    ILogger<VehiclePhotoService> logger) : IVehiclePhotoService
{
 
    private const int MaxPhotosPerVehicle = 120;

    public async Task<IReadOnlyList<VehiclePhotoResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        return (await repository.ListByVehicleAsync(vehicleId, ct)).Select(p => p.ToResponse(vehicle.CoverPhotoId)).ToList();
    }

    public async Task<VehiclePhotoResponse> GetAsync(Guid id, CancellationToken ct = default)
    {
        var photo = await GetOwnedOrThrowAsync(id, ct);
        return photo.ToResponse(photo.Vehicle.CoverPhotoId);
    }

    public async Task<VehiclePhotoResponse> UploadAsync(Guid vehicleId, VehiclePhotoUploadForm form, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        if (await repository.CountByVehicleAsync(vehicle.Id, ct) >= MaxPhotosPerVehicle)
        {
            throw new BusinessRuleException($"Limite de {MaxPhotosPerVehicle} fotos por veículo atingido.");
        }

        var kind = await FileSignature.ValidateAsync(
            form.File, UploadLimits.MaxPhotoBytes, FileSignature.Images, "uma imagem JPEG, PNG ou WEBP", ct);

        var key = StorageKeys.VehiclePhoto(vehicle.UserId, vehicle.Id, kind.Extension);
        await using (var stream = form.File!.OpenReadStream())
        {
            await storage.UploadAsync(key, stream, kind.ContentType, ct);
        }

        var angle = form.Angle!.Value;
        var photo = new VehiclePhoto
        {
            VehicleId = vehicle.Id,
            Angle = angle,
            AzimuthDegrees = form.AzimuthDegrees ?? EntityMappings.DefaultAzimuth(angle),
            ElevationDegrees = form.ElevationDegrees,
            Sequence = form.Sequence ?? (await repository.GetMaxSequenceAsync(vehicle.Id, ct) ?? -1) + 1,
            ContentType = kind.ContentType,
            SizeBytes = form.File.Length,
            ObjectKey = key,
        };
        repository.Add(photo);

        if (form.IsCover == true || vehicle.CoverPhotoId is null)
        {
            vehicle.CoverPhotoId = photo.Id;
        }

        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch
        {
            await StorageCleanup.TryDeleteAsync(storage, key, logger);
            throw;
        }

        return photo.ToResponse(vehicle.CoverPhotoId);
    }

    public async Task<VehiclePhotoResponse> UpdateAsync(Guid id, VehiclePhotoUpdateRequest request, CancellationToken ct = default)
    {
        var photo = await GetOwnedOrThrowAsync(id, ct);
        photo.Angle = request.Angle!.Value;
        photo.AzimuthDegrees = request.AzimuthDegrees ?? EntityMappings.DefaultAzimuth(photo.Angle);
        photo.ElevationDegrees = request.ElevationDegrees;
        photo.Sequence = request.Sequence!.Value;

        var vehicle = photo.Vehicle;
        if (request.IsCover == true)
        {
            vehicle.CoverPhotoId = photo.Id;
        }
        else if (request.IsCover == false && vehicle.CoverPhotoId == photo.Id)
        {
            
            vehicle.CoverPhotoId = await repository.GetFirstIdAsync(vehicle.Id, photo.Id, ct);
        }

        await uow.SaveChangesAsync(ct);
        return photo.ToResponse(vehicle.CoverPhotoId);
    }

    public async Task<StoredFile> DownloadAsync(Guid id, CancellationToken ct = default)
    {
        var photo = await GetOwnedOrThrowAsync(id, ct);
        var file = await storage.DownloadAsync(photo.ObjectKey, ct)
                   ?? throw new NotFoundException("Foto não encontrada no armazenamento.");
        return file with { ContentType = photo.ContentType };
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var photo = await GetOwnedOrThrowAsync(id, ct);
        var vehicle = photo.Vehicle;
        if (vehicle.CoverPhotoId == photo.Id)
        {
            vehicle.CoverPhotoId = await repository.GetFirstIdAsync(vehicle.Id, photo.Id, ct);
        }

        repository.Remove(photo);
        await uow.SaveChangesAsync(ct);
        await StorageCleanup.TryDeleteAsync(storage, photo.ObjectKey, logger);
    }

    
    public async Task DeleteAllAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        var photos = await repository.ListTrackedByVehicleAsync(vehicle.Id, ct);
        if (photos.Count == 0) return;

        repository.RemoveRange(photos);
        vehicle.CoverPhotoId = null;
        await uow.SaveChangesAsync(ct);

        foreach (var photo in photos)
        {
            await StorageCleanup.TryDeleteAsync(storage, photo.ObjectKey, logger);
        }
    }

    private async Task<VehiclePhoto> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await repository.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Foto não encontrada.");
}

public sealed class VehicleDocumentService(
    IVehicleDocumentRepository repository,
    IMaintenanceRepository maintenances,
    IVehicleOwnershipGuard guard,
    IFileStorage storage,
    IUnitOfWork uow,
    ICurrentUser currentUser,
    ILogger<VehicleDocumentService> logger) : IVehicleDocumentService
{
    private const int MaxDocumentsPerVehicle = 500;

    public async Task<IReadOnlyList<DocumentResponse>> ListAsync(Guid vehicleId, Guid? maintenanceId, CancellationToken ct = default)
    {
        await guard.GetOwnedVehicleAsync(vehicleId, ct);
        return (await repository.ListByVehicleAsync(vehicleId, maintenanceId, ct)).Select(d => d.ToResponse()).ToList();
    }

    public async Task<DocumentResponse> GetAsync(Guid id, CancellationToken ct = default) =>
        (await GetOwnedOrThrowAsync(id, ct)).ToResponse();

    public async Task<DocumentResponse> UploadAsync(Guid vehicleId, DocumentUploadForm form, CancellationToken ct = default)
    {
        var vehicle = await guard.GetOwnedVehicleAsync(vehicleId, ct);
        if (await repository.CountByVehicleAsync(vehicle.Id, ct) >= MaxDocumentsPerVehicle)
        {
            throw new BusinessRuleException($"Limite de {MaxDocumentsPerVehicle} arquivos por veículo atingido.");
        }

        await EnsureMaintenanceBelongsToVehicleAsync(form.MaintenanceId, vehicle.Id, ct);
        var kind = await FileSignature.ValidateAsync(
            form.File, UploadLimits.MaxDocumentBytes, FileSignature.Documents, "um PDF ou uma imagem JPEG, PNG ou WEBP", ct);

        var fileName = FileSignature.SanitizeFileName(form.File!.FileName, kind);
        var key = StorageKeys.VehicleDocument(vehicle.UserId, vehicle.Id, kind.Extension);
        await using (var stream = form.File.OpenReadStream())
        {
            await storage.UploadAsync(key, stream, kind.ContentType, ct);
        }

        var document = new VehicleDocument
        {
            VehicleId = vehicle.Id,
            MaintenanceRecordId = form.MaintenanceId,
            Title = string.IsNullOrWhiteSpace(form.Title) ? Path.GetFileNameWithoutExtension(fileName) : form.Title.Trim(),
            FileName = fileName,
            ContentType = kind.ContentType,
            SizeBytes = form.File.Length,
            ObjectKey = key,
        };
        repository.Add(document);

        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch
        {
            await StorageCleanup.TryDeleteAsync(storage, key, logger);
            throw;
        }

        return document.ToResponse();
    }

    public async Task<DocumentResponse> UpdateAsync(Guid id, DocumentUpdateRequest request, CancellationToken ct = default)
    {
        var document = await GetOwnedOrThrowAsync(id, ct);
        await EnsureMaintenanceBelongsToVehicleAsync(request.MaintenanceId, document.VehicleId, ct);

        document.Title = request.Title.Trim();
        document.MaintenanceRecordId = request.MaintenanceId;
        await uow.SaveChangesAsync(ct);
        return document.ToResponse();
    }

    public async Task<(StoredFile File, string FileName)> DownloadAsync(Guid id, CancellationToken ct = default)
    {
        var document = await GetOwnedOrThrowAsync(id, ct);
        var file = await storage.DownloadAsync(document.ObjectKey, ct)
                   ?? throw new NotFoundException("Arquivo não encontrado no armazenamento.");
        return (file with { ContentType = document.ContentType }, document.FileName);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var document = await GetOwnedOrThrowAsync(id, ct);
        repository.Remove(document);
        await uow.SaveChangesAsync(ct);
        await StorageCleanup.TryDeleteAsync(storage, document.ObjectKey, logger);
    }

    private async Task EnsureMaintenanceBelongsToVehicleAsync(Guid? maintenanceId, Guid vehicleId, CancellationToken ct)
    {
        if (maintenanceId is null) return;

        var maintenance = await maintenances.GetOwnedAsync(maintenanceId.Value, currentUser.UserId, ct);
        if (maintenance is null || maintenance.VehicleId != vehicleId)
        {
            throw new NotFoundException("Manutenção não encontrada para este veículo.");
        }
    }

    private async Task<VehicleDocument> GetOwnedOrThrowAsync(Guid id, CancellationToken ct) =>
        await repository.GetOwnedAsync(id, currentUser.UserId, ct)
        ?? throw new NotFoundException("Arquivo não encontrado.");
}


public static class StorageCleanup
{
    public static async Task TryDeleteAsync(IFileStorage storage, string key, ILogger logger)
    {
        try
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Não foi possível apagar o objeto {Key} do storage.", key);
        }
    }

    public static async Task TryDeletePrefixAsync(IFileStorage storage, string prefix, ILogger logger)
    {
        try
        {
            await storage.DeleteByPrefixAsync(prefix, CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Não foi possível apagar os objetos com prefixo {Prefix} do storage.", prefix);
        }
    }
}
