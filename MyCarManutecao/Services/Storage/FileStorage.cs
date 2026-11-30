using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Microsoft.Extensions.Options;
using MyCarManutecao.Options;

namespace MyCarManutecao.Services.Storage;


public sealed record StoredFile(Stream Content, string ContentType, long Length);


public interface IFileStorage
{
    Task UploadAsync(string key, Stream content, string contentType, CancellationToken ct = default);


    Task<StoredFile?> DownloadAsync(string key, CancellationToken ct = default);

    Task DeleteAsync(string key, CancellationToken ct = default);

    
    Task DeleteByPrefixAsync(string prefix, CancellationToken ct = default);

    Task EnsureBucketExistsAsync(CancellationToken ct = default);
}


public static class StorageKeys
{
    public static string UserPrefix(Guid userId) => $"users/{userId:N}/";

    public static string VehiclePrefix(Guid userId, Guid vehicleId) => $"{UserPrefix(userId)}vehicles/{vehicleId:N}/";

    public static string VehiclePhoto(Guid userId, Guid vehicleId, string extension) =>
        $"{VehiclePrefix(userId, vehicleId)}photos/{Guid.CreateVersion7():N}{extension}";

    public static string VehicleDocument(Guid userId, Guid vehicleId, string extension) =>
        $"{VehiclePrefix(userId, vehicleId)}documents/{Guid.CreateVersion7():N}{extension}";
}

public sealed class S3FileStorage(IAmazonS3 s3, IOptions<StorageOptions> options) : IFileStorage
{
    private readonly string _bucket = options.Value.BucketName;

    public async Task UploadAsync(string key, Stream content, string contentType, CancellationToken ct = default)
    {
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false,
            // Assinatura do payload inteiro (sem aws-chunked): mais compatível com storages S3 não-AWS.
            UseChunkEncoding = false,
        }, ct);
    }

    public async Task<StoredFile?> DownloadAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var response = await s3.GetObjectAsync(_bucket, key, ct);
            return new StoredFile(response.ResponseStream, response.Headers.ContentType, response.ContentLength);
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task DeleteAsync(string key, CancellationToken ct = default) =>
        s3.DeleteObjectAsync(_bucket, key, ct);

    public async Task DeleteByPrefixAsync(string prefix, CancellationToken ct = default)
    {
        
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        string? continuation = null;
        do
        {
            var page = await s3.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = _bucket,
                Prefix = prefix,
                ContinuationToken = continuation,
                MaxKeys = 1000,
            }, ct);

            var keys = page.S3Objects?.Select(o => new KeyVersion { Key = o.Key }).ToList() ?? [];
            if (keys.Count > 0)
            {
                await s3.DeleteObjectsAsync(new DeleteObjectsRequest { BucketName = _bucket, Objects = keys }, ct);
            }

            continuation = page.IsTruncated == true ? page.NextContinuationToken : null;
        } while (continuation is not null);
    }

    public async Task EnsureBucketExistsAsync(CancellationToken ct = default)
    {
        if (await AmazonS3Util.DoesS3BucketExistV2Async(s3, _bucket)) return;

        try
        {
            await s3.PutBucketAsync(new PutBucketRequest { BucketName = _bucket, UseClientRegion = true }, ct);
        }
        catch (AmazonS3Exception e) when (e.ErrorCode is "BucketAlreadyOwnedByYou" or "BucketAlreadyExists")
        {
            // Outra instância criou ao mesmo tempo.
        }
    }
}


public sealed class StorageBucketInitializer(IFileStorage storage, ILogger<StorageBucketInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            await storage.EnsureBucketExistsAsync(cts.Token);
            logger.LogInformation("Storage de arquivos pronto.");
        }
        catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(e, "Storage de arquivos indisponível. Upload/download de fotos e notas vão falhar até ele voltar.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
