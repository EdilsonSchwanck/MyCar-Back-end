using MyCarManutecao.DTOs.Auth;
using MyCarManutecao.DTOs.Documents;
using MyCarManutecao.Services.Storage;
using MyCarManutecao.DTOs.Fuel;
using MyCarManutecao.DTOs.History;
using MyCarManutecao.DTOs.Maintenances;
using MyCarManutecao.DTOs.Reminders;
using MyCarManutecao.DTOs.Vehicles;

namespace MyCarManutecao.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginWithGoogleAsync(GoogleLoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default);
    Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct = default);
    Task LogoutAllAsync(CancellationToken ct = default);
    Task<AuthResponse> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);
    void RequestPasswordReset(ForgotPasswordRequest request);
}

public interface IAccountService
{
    Task<UserResponse> GetMeAsync(CancellationToken ct = default);
    Task DeleteMeAsync(CancellationToken ct = default);
}

public interface IVehicleService
{
    Task<IReadOnlyList<VehicleResponse>> ListAsync(CancellationToken ct = default);
    Task<VehicleResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<VehicleResponse> CreateAsync(VehicleRequest request, CancellationToken ct = default);
    Task<VehicleResponse> UpdateAsync(Guid id, VehicleRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IVehicleInsightsService
{
    Task<VehicleHealthResponse> GetHealthAsync(Guid vehicleId, CancellationToken ct = default);
    Task<VehicleHistorySummaryResponse> GetHistorySummaryAsync(Guid vehicleId, CancellationToken ct = default);
    Task<FuelStatsResponse> GetFuelStatsAsync(Guid vehicleId, CancellationToken ct = default);
}

public interface IVehicleHistoryService
{
    Task<HistoryCostsResponse> GetCostsAsync(Guid vehicleId, CancellationToken ct = default);
    Task<HistoryStatsResponse> GetStatsAsync(Guid vehicleId, CancellationToken ct = default);
    Task<CategorySpendingResponse> GetSpendingByCategoryAsync(Guid vehicleId, CancellationToken ct = default);
}

public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default);
    Task<MaintenanceResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<MaintenanceResponse> CreateAsync(Guid vehicleId, MaintenanceRequest request, CancellationToken ct = default);
    Task<MaintenanceResponse> UpdateAsync(Guid id, MaintenanceRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IFuelRecordService
{
    Task<IReadOnlyList<FuelRecordResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default);
    Task<FuelRecordResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<FuelRecordResponse> CreateAsync(Guid vehicleId, FuelRecordRequest request, CancellationToken ct = default);
    Task<FuelRecordResponse> UpdateAsync(Guid id, FuelRecordRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IVehiclePhotoService
{
    Task<IReadOnlyList<VehiclePhotoResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default);
    Task<VehiclePhotoResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<VehiclePhotoResponse> UploadAsync(Guid vehicleId, VehiclePhotoUploadForm form, CancellationToken ct = default);
    Task<VehiclePhotoResponse> UpdateAsync(Guid id, VehiclePhotoUpdateRequest request, CancellationToken ct = default);
    Task<StoredFile> DownloadAsync(Guid id, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task DeleteAllAsync(Guid vehicleId, CancellationToken ct = default);
}

public interface IVehicleDocumentService
{
    Task<IReadOnlyList<DocumentResponse>> ListAsync(Guid vehicleId, Guid? maintenanceId, CancellationToken ct = default);
    Task<DocumentResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<DocumentResponse> UploadAsync(Guid vehicleId, DocumentUploadForm form, CancellationToken ct = default);
    Task<DocumentResponse> UpdateAsync(Guid id, DocumentUpdateRequest request, CancellationToken ct = default);
    Task<(StoredFile File, string FileName)> DownloadAsync(Guid id, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IReminderService
{
    Task<IReadOnlyList<ReminderResponse>> ListAsync(Guid vehicleId, CancellationToken ct = default);
    Task<ReminderResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<ReminderResponse> CreateAsync(Guid vehicleId, ReminderRequest request, CancellationToken ct = default);
    Task<ReminderResponse> UpdateAsync(Guid id, ReminderRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<UpcomingReminderResponse>> ListUpcomingAsync(bool onlyAlerts, CancellationToken ct = default);
    Task<ReminderResponse> CompleteAsync(Guid id, CompleteReminderRequest request, CancellationToken ct = default);
    Task<ReminderResponse> SetDoneAsync(Guid id, bool isDone, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
