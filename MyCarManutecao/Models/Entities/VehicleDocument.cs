namespace MyCarManutecao.Models.Entities;

/// <summary>
/// Arquivo do veículo guardado no storage de objetos (RustFS/S3): nota fiscal em PDF ou foto do comprovante.
/// O banco guarda só os metadados; o conteúdo fica no bucket, na chave <see cref="ObjectKey"/>.
/// </summary>
public class VehicleDocument : VehicleOwnedEntity
{
    /// <summary>Manutenção à qual a nota pertence (opcional). Se a manutenção for apagada, o vínculo vira nulo.</summary>
    public Guid? MaintenanceRecordId { get; set; }
    public MaintenanceRecord? MaintenanceRecord { get; set; }

    public string Title { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Chave do objeto no bucket. Nunca é montada com o nome enviado pelo usuário.</summary>
    public string ObjectKey { get; set; } = string.Empty;
}
