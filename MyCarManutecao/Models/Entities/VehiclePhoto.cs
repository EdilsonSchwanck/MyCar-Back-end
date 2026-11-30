using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Models.Entities;

/// <summary>
/// Foto do veículo tirada de um ângulo. O conjunto de fotos serve para a galeria
/// e como base para montar o modelo 3D no app (fotogrametria).
/// A foto é imutável: para "trocar", envia uma nova e apaga a antiga.
/// </summary>
public class VehiclePhoto : VehicleOwnedEntity
{
    public VehiclePhotoAngle Angle { get; set; }

    /// <summary>Ângulo horizontal ao redor do carro, visto de cima, sentido horário: 0 = frente, 90 = lado direito, 180 = traseira, 270 = lado esquerdo.</summary>
    public double? AzimuthDegrees { get; set; }

    /// <summary>Altura da câmera: 0 = altura do carro, positivo = de cima, negativo = de baixo.</summary>
    public double? ElevationDegrees { get; set; }

    /// <summary>Ordem de captura (o 3D usa as fotos em sequência).</summary>
    public int Sequence { get; set; }

    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Chave do objeto no bucket. Nunca é montada com o nome enviado pelo usuário.</summary>
    public string ObjectKey { get; set; } = string.Empty;
}
