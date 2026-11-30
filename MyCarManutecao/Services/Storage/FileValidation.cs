using System.Text;
using MyCarManutecao.Exceptions;

namespace MyCarManutecao.Services.Storage;

public sealed record FileKind(string ContentType, string Extension);


public static class UploadLimits
{
    public const long MaxPhotoBytes = 10 * 1024 * 1024;     // 10 MB
    public const long MaxDocumentBytes = 20 * 1024 * 1024;  // 20 MB

  
    public const long MultipartOverhead = 64 * 1024;

    public const long MaxPhotoRequestBytes = MaxPhotoBytes + MultipartOverhead;
    public const long MaxDocumentRequestBytes = MaxDocumentBytes + MultipartOverhead;
}


public static class FileSignature
{
    public static readonly FileKind Jpeg = new("image/jpeg", ".jpg");
    public static readonly FileKind Png = new("image/png", ".png");
    public static readonly FileKind Webp = new("image/webp", ".webp");
    public static readonly FileKind Pdf = new("application/pdf", ".pdf");

    public static readonly IReadOnlyList<FileKind> Images = [Jpeg, Png, Webp];
    public static readonly IReadOnlyList<FileKind> Documents = [Pdf, Jpeg, Png, Webp];

    public static async Task<FileKind?> DetectAsync(Stream stream, CancellationToken ct = default)
    {
        var header = new byte[12];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        stream.Position = 0;
        var h = header.AsSpan(0, read);

        if (h.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return Jpeg;
        if (h.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return Png;
        if (h.Length >= 12 && h[..4].SequenceEqual("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8)) return Webp;
        if (h.StartsWith("%PDF-"u8)) return Pdf;
        return null;
    }

    
    public static async Task<FileKind> ValidateAsync(
        IFormFile? file, long maxBytes, IReadOnlyList<FileKind> allowed, string allowedDescription, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            throw new BusinessRuleException("Envie um arquivo no campo 'file'.");
        }

        if (file.Length > maxBytes)
        {
            throw new BusinessRuleException($"O arquivo pode ter no máximo {maxBytes / (1024 * 1024)} MB.");
        }

        await using var stream = file.OpenReadStream();
        var kind = await DetectAsync(stream, ct);
        if (kind is null || !allowed.Contains(kind))
        {
            throw new BusinessRuleException($"Tipo de arquivo não permitido. Envie {allowedDescription}.");
        }

        return kind;
    }

    
    public static string SanitizeFileName(string? name, FileKind kind)
    {
        var baseName = Path.GetFileNameWithoutExtension(Path.GetFileName(name ?? string.Empty));
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(baseName.Length);
        foreach (var c in baseName)
        {
            if (!char.IsControl(c) && !invalid.Contains(c)) sb.Append(c);
        }

        var clean = sb.ToString().Trim().Trim('.');
        if (clean.Length == 0) clean = "arquivo";
        if (clean.Length > 150) clean = clean[..150];
        return clean + kind.Extension;
    }
}
